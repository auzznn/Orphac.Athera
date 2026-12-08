using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Orphac.Athera.Api.Cli;
using Orphac.Athera.Api.Endpoints;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Api.Workers;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Integration;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

var isMigrateMode = args.Contains("--migrate", StringComparer.OrdinalIgnoreCase);
var isSeedDemoMode = args.Contains("--seed-demo", StringComparer.OrdinalIgnoreCase);
var isProtectTokensMode = args.Contains("--protect-identity-tokens", StringComparer.OrdinalIgnoreCase);
var createOperatorIndex = Array.FindIndex(args, a => string.Equals(a, "--create-operator", StringComparison.OrdinalIgnoreCase));
var disableOperatorIndex = Array.FindIndex(args, a => string.Equals(a, "--disable-operator", StringComparison.OrdinalIgnoreCase));
var isCreateOperatorMode = createOperatorIndex >= 0;
var isDisableOperatorMode = disableOperatorIndex >= 0;
var openApiIndex = Array.FindIndex(args, a => string.Equals(a, "--export-openapi", StringComparison.OrdinalIgnoreCase));
var isOpenApiMode = openApiIndex >= 0;

var mutatingModeCount = new[] { isMigrateMode, isSeedDemoMode, isProtectTokensMode, isCreateOperatorMode, isDisableOperatorMode }.Count(x => x);

if (isCreateOperatorMode && isDisableOperatorMode)
{
    throw new InvalidOperationException("--create-operator and --disable-operator must run separately.");
}

if ((isCreateOperatorMode || isDisableOperatorMode) && (isMigrateMode || isSeedDemoMode || isProtectTokensMode))
{
    throw new InvalidOperationException("Operator administration must run separately from migration and maintenance modes.");
}

if (isProtectTokensMode && (isMigrateMode || isSeedDemoMode))
{
    throw new InvalidOperationException("--protect-identity-tokens must run separately from migration and demo seeding.");
}

if (isOpenApiMode && mutatingModeCount > 0)
{
    throw new InvalidOperationException("--export-openapi cannot be combined with mutating CLI modes.");
}

var builder = WebApplication.CreateBuilder(args);


var connectionKey = (isMigrateMode || isSeedDemoMode || isProtectTokensMode || isCreateOperatorMode || isDisableOperatorMode)
    ? "ConnectionStrings:Migrator"
    : "ConnectionStrings:Runtime";

builder.Services.Configure<SecurityOptions>(builder.Configuration.GetSection("Security"));
builder.Services.Configure<AccountMailOptions>(builder.Configuration.GetSection("Security:AccountMail"));
builder.Services.AddTransient<IAccountSecurityMail, SmtpAccountSecurityMail>();

var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName(AtheraDataProtection.ApplicationName);
if (isOpenApiMode)
{
    // Export-only mode: ephemeral in-memory key ring, no traffic, no DB.
    dataProtection.UseEphemeralDataProtectionProvider();
}
else
{
    AtheraDataProtection.ConfigureDurable(dataProtection, builder.Configuration);
}

builder.Services.AddDbContext<AtheraDbContext>((sp, options) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var connectionString = config[connectionKey];
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        if (!isOpenApiMode)
        {
            throw new InvalidOperationException(
                $"Missing required PostgreSQL connection string '{connectionKey}'. Configure via environment or local secret store.");
        }

        connectionString = "Host=127.0.0.1;Port=55433;Database=openapi_schema_only;Username=athera_app;Password=schema_only";
    }

    options.UseAtheraNpgsql(connectionString);
});

builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<AtheraDbContext>()
.AddDefaultTokenProviders()
.AddSignInManager<AtheraSignInManager>();

builder.Services.AddSingleton<IPasswordHasher<ApplicationUser>, AtheraPasswordHasher>();
builder.Services.AddScoped<IUserStore<ApplicationUser>, ProtectedUserStore>();
builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.AddSingleton<LoginAttemptLimiter>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<PostgresTicketStore>();
builder.Services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
    .Configure<PostgresTicketStore>((options, store) => options.SessionStore = store);

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
    options.OnRefreshingPrincipal = context =>
    {
        if (context.NewPrincipal is not null && Guid.TryParse(
            context.CurrentPrincipal?.FindFirst(PostgresTicketStore.SessionIdClaim)?.Value, out var sid))
        {
            PostgresTicketStore.SetSessionClaim(context.NewPrincipal, sid);
        }
        return Task.CompletedTask;
    };
});

var useLoopbackHttpCookies = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing");

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = AtheraPlane.Read(builder.Configuration).SessionCookie();
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = useLoopbackHttpCookies
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.Path = "/";
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    // Sliding renewal stays off: the ticket store enforces idle expiry in the
    // session row, and suppressing handler renewal stops a slow parallel
    // request from appending a cookie for a retired session id over the
    // rotated replacement on response completion.
    options.SlidingExpiration = false;
    var validate = options.Events.OnValidatePrincipal;
    options.Events.OnValidatePrincipal = async ctx =>
    {
        await validate(ctx);
        ctx.ShouldRenew = false;
    };
    options.Events.OnRedirectToLogin = async ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        ctx.Response.ContentType = "application/problem+json";
        HealthAndAuthEndpoints.SetNoStoreHeaders(ctx.HttpContext);
        await ctx.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Authentication required",
            Detail = "Sign in to access this resource.",
            Extensions =
            {
                ["errorCode"] = "unauthenticated",
                ["traceId"] = ctx.HttpContext.TraceIdentifier
            }
        });
    };
    options.Events.OnRedirectToAccessDenied = async ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        ctx.Response.ContentType = "application/problem+json";
        HealthAndAuthEndpoints.SetNoStoreHeaders(ctx.HttpContext);
        await ctx.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "Forbidden",
            Detail = "You are not authorized for this action.",
            Extensions =
            {
                ["errorCode"] = "forbidden",
                ["traceId"] = ctx.HttpContext.TraceIdentifier
            }
        });
    };
});

// Sign-in-only rotation scheme: shares the application cookie name, ticket
// protector and session store so the replacement handle is readable by the
// application scheme on the next request, but it never authenticates.
builder.Services.AddAuthentication().AddCookie(SessionRotation.Scheme);
builder.Services.AddOptions<CookieAuthenticationOptions>(SessionRotation.Scheme)
    .Configure<IServiceProvider>((options, sp) =>
    {
        var app = sp.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);
        options.Cookie = app.Cookie;
        options.SessionStore = app.SessionStore;
        options.TicketDataFormat = app.TicketDataFormat;
        options.CookieManager = new RotationCookieManager(app.CookieManager);
    });

builder.Services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.TwoFactorUserIdScheme)
    .Configure(options =>
    {
        options.Cookie.Name = AtheraPlane.Read(builder.Configuration).MfaPendingCookie();
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = useLoopbackHttpCookies
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.Cookie.Path = "/";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
        options.SlidingExpiration = false;
    });

var passkeyOriginRaw = builder.Configuration["Security:Passkeys:Origin"];
PasskeyRelyingParty? passkeyRelyingParty = null;
if (!string.IsNullOrWhiteSpace(passkeyOriginRaw))
{
    var uri = new Uri(passkeyOriginRaw.Trim(), UriKind.Absolute);
    var loopbackHttp = useLoopbackHttpCookies && uri.IsLoopback && uri.Scheme == Uri.UriSchemeHttp;
    if ((uri.Scheme != Uri.UriSchemeHttps && !loopbackHttp)
        || uri.UserInfo.Length != 0 || uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0)
    {
        throw new InvalidOperationException(
            "Security:Passkeys:Origin must be one exact canonical HTTPS origin; loopback HTTP is allowed only in Development/Testing.");
    }

    passkeyRelyingParty = new PasskeyRelyingParty(uri.GetLeftPart(UriPartial.Authority), uri.Host);
}

var passkeyOriginConfigured = passkeyRelyingParty;
builder.Services.AddSingleton(passkeyRelyingParty ?? PasskeyRelyingParty.Unconfigured);
builder.Services.Configure<IdentityPasskeyOptions>(options =>
{
    if (passkeyOriginConfigured is null)
    {
        return;
    }

    options.ServerDomain = passkeyOriginConfigured.Host;
    options.UserVerificationRequirement = "required";
    options.ValidateOrigin = ctx => ValueTask.FromResult(
        !ctx.CrossOrigin
        && string.Equals(ctx.Origin, passkeyOriginConfigured.Origin, StringComparison.Ordinal));
});

var trustedProxyEntries = (builder.Configuration["Security:TrustedProxyAddresses"] ?? string.Empty)
    .Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
var trustedProxies = new List<System.Net.IPAddress>();
foreach (var entry in trustedProxyEntries)
{
    if (!System.Net.IPAddress.TryParse(entry, out var parsed))
    {
        throw new InvalidOperationException(
            $"Security:TrustedProxyAddresses entry '{entry}' is not a valid IP literal.");
    }

    trustedProxies.Add(parsed);
}

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
    options.ForwardLimit = 1;
    options.KnownProxies.Clear();
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Add(System.Net.IPAddress.Loopback);
    options.KnownProxies.Add(System.Net.IPAddress.IPv6Loopback);
    foreach (var proxy in trustedProxies)
    {
        options.KnownProxies.Add(proxy);
    }
});

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = AtheraPlane.Read(builder.Configuration).CsrfCookie();
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = useLoopbackHttpCookies
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.HeaderName = "X-CSRF-Token";
});

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddOptions<AssistantOptions>()
    .Bind(builder.Configuration.GetSection("Assistant"))
    .Validate(options => options.TimeoutSeconds > 0, "Assistant:TimeoutSeconds must be positive.")
    .Validate(
        options => !options.Enabled || (!string.IsNullOrWhiteSpace(options.ServiceKey) && options.ServiceKey.Length >= 32),
        "Assistant:ServiceKey must be at least 32 characters when Assistant:ServiceUrl is set.")
    .ValidateOnStart();
builder.Services.AddSingleton<AssistantRunToken>();
builder.Services.AddHttpClient<AssistantServiceClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<AssistantOptions>>().Value;
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
    client.MaxResponseContentBufferSize = 8 * 1024 * 1024;
    if (options.Enabled)
    {
        var serviceUrl = options.ServiceUrl!.TrimEnd('/') + "/";
        client.BaseAddress = new Uri(serviceUrl, UriKind.Absolute);
        if (!string.IsNullOrWhiteSpace(options.ServiceKey))
        {
            client.DefaultRequestHeaders.Add("X-Athera-Service-Key", options.ServiceKey);
        }
    }
});
builder.Services.AddScoped<TenantScopeExecutor>();
builder.Services.AddSingleton(typeof(AtheraPlaneKind), _ => AtheraPlane.Read(builder.Configuration));
builder.Services.AddOptions<OperatorAccessOptions>()
    .Bind(builder.Configuration.GetSection(OperatorAccessOptions.SectionName));
builder.Services.AddHttpClient();
builder.Services.AddSingleton<JwksCache>();
builder.Services.AddScoped<OperatorDb>();
builder.Services.AddScoped<TenantOutboxProcessor>();
builder.Services.AddSingleton<ITenantOutboxSignal, TenantOutboxSignal>();
builder.Services.AddHostedService<OutboxBackgroundWorker>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi("v1");

var app = builder.Build();
var plane = AtheraPlane.Read(app.Configuration);

app.UseExceptionHandler();
if (plane.IsOperator())
{
    // First middleware on the operator plane: it must see the raw connection
    // remote address, so it runs before UseForwardedHeaders — which is therefore
    // customer-plane only (the access connector is a local peer by design).
    app.UseMiddleware<OperatorAccessGate>();
}
else
{
    app.UseForwardedHeaders();
}
app.UseAuthentication();
app.UseMiddleware<AssistantRunMiddleware>();
app.UseMiddleware<CsrfProtectionMiddleware>();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi("/openapi/{documentName}.json").AllowAnonymous();
}

// S51 plane separation: one codebase, two deployments. The customer plane never
// maps operator routes and never holds the operator database credential; the
// operator plane maps only health, the auth family and the operator routes.
var servingMode = !isMigrateMode && !isSeedDemoMode && !isProtectTokensMode
    && !isCreateOperatorMode && !isDisableOperatorMode && !isOpenApiMode;
var operatorConnectionPresent = !string.IsNullOrWhiteSpace(app.Configuration["ConnectionStrings:Operator"]);
if (servingMode)
{
    if (!plane.IsOperator() && operatorConnectionPresent)
    {
        throw new InvalidOperationException("The customer plane must not hold ConnectionStrings:Operator; remove it or set Athera:Plane=Operator.");
    }

    if (plane.IsOperator() && !operatorConnectionPresent)
    {
        throw new InvalidOperationException("ConnectionStrings:Operator is required when Athera:Plane=Operator.");
    }

    if (plane.IsOperator())
    {
        var access = app.Configuration.GetSection(OperatorAccessOptions.SectionName).Get<OperatorAccessOptions>() ?? new OperatorAccessOptions();
        var devOrTest = app.Environment.IsDevelopment() || string.Equals(app.Environment.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase);
        var assertion = access.ProxyAssertion;
        if (!devOrTest)
        {
            if (!assertion.IsComplete || access.AllowedNetworks.Length == 0)
            {
                throw new InvalidOperationException(
                    "The operator plane refuses to start outside Development/Testing without a complete OperatorConsole:Access:ProxyAssertion (Header, JwksUrl, Issuer, Audience, Algorithms, EmailClaim) and a non-empty AllowedNetworks.");
            }
        }

        if (assertion is { IsEmpty: false, IsComplete: false })
        {
            throw new InvalidOperationException("OperatorConsole:Access:ProxyAssertion is partially configured; Header, JwksUrl, Issuer, Audience, Algorithms and EmailClaim are all required.");
        }

        foreach (var cidr in access.AllowedNetworks)
        {
            try
            {
                System.Net.IPNetwork.Parse(cidr.Trim());
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"OperatorConsole:Access:AllowedNetworks entry '{cidr}' is not a valid CIDR.", ex);
            }
        }
    }
}

if (plane.IsOperator())
{
    ValidateCustomerAppBaseUrl(app.Configuration, app.Environment);
    ValidateOperatorConsoleBaseUrl(app.Configuration, app.Environment);
}

app.MapHealthAndAuthEndpoints();
app.MapSecurityAuthEndpoints();
app.MapAccountCredentialEndpoints();
app.MapAccountSetupEndpoints();

if (!plane.IsOperator() || isOpenApiMode)
{
    app.MapWorkspaceEndpoints();
    app.MapAssistantEndpoints();
    app.MapAdminAndApprovalEndpoints();
    app.MapMasterDataEndpoints();
    app.MapFinanceEndpoints();
    app.MapProcurementEndpoints();
    app.MapReceivingEndpoints();
    app.MapReturnsEndpoints();
    app.MapInventoryEndpoints();
    app.MapPayablesEndpoints();
    app.MapPaymentsAndBankingEndpoints();
    app.MapSalesOrdersEndpoints();
    app.MapFulfillmentEndpoints();
    app.MapBillingEndpoints();
    app.MapReceivablesEndpoints();
    app.MapReportsEndpoints();
    if (DevConsole.IsEnabled(app.Environment, app.Configuration) || isOpenApiMode)
    {
        app.MapDevConsoleEndpoints();
    }
}

if (plane.IsOperator() || isOpenApiMode)
{
    app.MapOperatorConsoleEndpoints();
    app.MapOperatorConsoleMutationEndpoints();
    app.MapOperatorConsoleUserActionEndpoints();
    app.MapOperatorTeamEndpoints();
}

var configuredKey = app.Configuration["Security:DocumentDownloadSigningKey"];
byte[] downloadSigningKey;
if (!string.IsNullOrWhiteSpace(configuredKey))
{
    downloadSigningKey = SHA256.HashData(Encoding.UTF8.GetBytes(configuredKey));
}
else if (app.Environment.IsDevelopment() || isOpenApiMode || isMigrateMode || isSeedDemoMode || isProtectTokensMode || isCreateOperatorMode || isDisableOperatorMode)
{
    downloadSigningKey = RandomNumberGenerator.GetBytes(32);
}
else
{
    throw new InvalidOperationException("Security:DocumentDownloadSigningKey is required.");
}

app.MapDocumentsEndpoints(downloadSigningKey);

if (isMigrateMode)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AtheraDbContext>();
    await db.Database.MigrateAsync();
    Console.WriteLine("PostgreSQL migrations applied successfully.");
    if (!isSeedDemoMode)
    {
        return;
    }
}

if (isSeedDemoMode)
{
    var demoPassword = Environment.GetEnvironmentVariable("ATHERA_DEMO_PASSWORD") ?? string.Empty;
    await DemoDataSeeder.SeedAsync(app.Services, app.Environment, app.Configuration, demoPassword, CancellationToken.None);
    Console.WriteLine("Disposable demo identities seeded successfully.");
    return;
}

if (isProtectTokensMode)
{
    var migratorConnectionString = app.Configuration["ConnectionStrings:Migrator"];
    if (string.IsNullOrWhiteSpace(migratorConnectionString))
    {
        throw new InvalidOperationException(
            "ConnectionStrings:Migrator is required for --protect-identity-tokens.");
    }

    using var scope = app.Services.CreateScope();
    var dp = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
    var sealedCount = await IdentityTokenMaintenance.ProtectLegacyTokensAsync(
        migratorConnectionString, dp, CancellationToken.None);
    Console.WriteLine($"Identity token protection complete: {sealedCount} legacy row(s) sealed; existing envelopes validated.");
    return;
}

if (isCreateOperatorMode)
{
    var email = createOperatorIndex + 1 < args.Length ? args[createOperatorIndex + 1].Trim() : string.Empty;
    var nameIndex = Array.FindIndex(args, a => string.Equals(a, "--name", StringComparison.OrdinalIgnoreCase));
    var displayName = nameIndex >= 0 && nameIndex + 1 < args.Length ? args[nameIndex + 1].Trim() : string.Empty;
    var roleIndex = Array.FindIndex(args, a => string.Equals(a, "--role", StringComparison.OrdinalIgnoreCase));
    var operatorRole = roleIndex >= 0 && roleIndex + 1 < args.Length ? args[roleIndex + 1].Trim().ToUpperInvariant() : "SUPER_ADMIN";
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(displayName) || displayName.Length > 160)
    {
        throw new InvalidOperationException("Usage: --create-operator <email> --name <display name> [--role SALES|SUPPORT|SUPER_ADMIN]; the account is password-less and a one-time setup link is printed once.");
    }

    if (operatorRole is not ("SALES" or "SUPPORT" or "SUPER_ADMIN"))
    {
        throw new InvalidOperationException("--role must be SALES, SUPPORT or SUPER_ADMIN (default SUPER_ADMIN: the CLI is the deployment-authority break-glass path).");
    }

    if (!Uri.TryCreate(app.Configuration["OperatorConsole:BaseUrl"], UriKind.Absolute, out _))
    {
        Console.Error.WriteLine("OperatorConsole:BaseUrl must be an absolute URL; it is the operator plane address the one-time setup link points at.");
        Environment.ExitCode = 1;
        return;
    }

    using var scope = app.Services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var db = scope.ServiceProvider.GetRequiredService<AtheraDbContext>();
    var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
    if (await userManager.FindByEmailAsync(email) is not null)
    {
        throw new InvalidOperationException("An account with that email already exists; operators are always new, dedicated accounts.");
    }

    var now = clock.GetUtcNow();
    await using var tx = await db.Database.BeginTransactionAsync();
    var user = new ApplicationUser
    {
        Id = Guid.NewGuid(),
        UserName = email,
        Email = email,
        EmailConfirmed = false
    };
    var identityResult = await userManager.CreateAsync(user);
    if (!identityResult.Succeeded)
    {
        throw new InvalidOperationException(string.Join(" ", identityResult.Errors.Select(e => e.Description)));
    }

    db.UserAccounts.Add(UserAccount.Create(user.Id, displayName, SupportedLocales.Indonesian, now));
    await db.SaveChangesAsync();
    await db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO operator.operators (user_id, display_name, role, status, created_at_utc, created_by, disabled_at_utc, version)
        VALUES ({user.Id}, {displayName}, {operatorRole}, 'ACTIVE', {now}, 'cli', NULL, 1)
        """);
    var payload = System.Text.Json.JsonSerializer.Serialize(new { email, displayName });
    await db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO operator.audit_events
          (event_id, operator_user_id, session_id, event_type, tenant_id, subject_type, subject_id, reason, payload_json, ip, user_agent, occurred_at_utc)
        VALUES
          ({Guid.NewGuid()}, NULL, NULL, 'OPERATOR_CREATED', NULL, 'Operator', {user.Id.ToString("D")}, NULL, {payload}::jsonb, NULL, NULL, {now})
        """);
    var (_, rawSetupToken) = await Orphac.Athera.Api.Endpoints.OperatorConsoleMutationEndpoints.IssueSetupTokenAsync(
        db, user.Id, null, "SETUP", now, CancellationToken.None);
    await tx.CommitAsync();
    Console.WriteLine($"Operator created: {email}");
    Console.WriteLine($"Setup link (shown once, expires in 72 hours): {Orphac.Athera.Api.Endpoints.OperatorConsoleMutationEndpoints.BuildSetupLink(app.Configuration, rawSetupToken, forOperator: true)}");
    return;
}

if (isDisableOperatorMode)
{
    var email = disableOperatorIndex + 1 < args.Length ? args[disableOperatorIndex + 1].Trim() : string.Empty;
    if (string.IsNullOrWhiteSpace(email))
    {
        throw new InvalidOperationException("Usage: --disable-operator <email>");
    }

    using var scope = app.Services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var db = scope.ServiceProvider.GetRequiredService<AtheraDbContext>();
    var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
    var user = await userManager.FindByEmailAsync(email)
        ?? throw new InvalidOperationException("No Identity account exists for that operator email.");
    var now = clock.GetUtcNow();
    await using var tx = await db.Database.BeginTransactionAsync();
    var changed = await db.Database.ExecuteSqlInterpolatedAsync($"""
        UPDATE operator.operators
        SET status = 'DISABLED', disabled_at_utc = {now}, version = version + 1
        WHERE user_id = {user.Id} AND status = 'ACTIVE'
        """);
    if (changed == 0)
    {
        throw new InvalidOperationException("That account is not an active operator.");
    }

    await db.Database.ExecuteSqlInterpolatedAsync($"""
        UPDATE identity.user_sessions
        SET revoked_at = {now}
        WHERE user_id = {user.Id} AND revoked_at IS NULL AND retired_at IS NULL
        """);
    var payload = System.Text.Json.JsonSerializer.Serialize(new { email });
    await db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO operator.audit_events
          (event_id, operator_user_id, session_id, event_type, tenant_id, subject_type, subject_id, reason, payload_json, ip, user_agent, occurred_at_utc)
        VALUES
          ({Guid.NewGuid()}, NULL, NULL, 'OPERATOR_DISABLED', NULL, 'Operator', {user.Id.ToString("D")}, NULL, {payload}::jsonb, NULL, NULL, {now})
        """);
    await tx.CommitAsync();
    Console.WriteLine($"Operator disabled: {email}");
    return;
}

if (isOpenApiMode)
{
    var outputPath = openApiIndex + 1 < args.Length
        ? args[openApiIndex + 1]
        : throw new ArgumentException("Usage: --export-openapi <outputPath>");

    app.Urls.Clear();
    app.Urls.Add("http://127.0.0.1:0");
    await app.StartAsync();

    try
    {
        using var scope = app.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredKeyedService<IOpenApiDocumentProvider>("v1");
        var document = await provider.GetOpenApiDocumentAsync(CancellationToken.None);
        var openApiJson = await document.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_1);
        var root = System.Text.Json.Nodes.JsonNode.Parse(openApiJson)!.AsObject();
        root["servers"] = new System.Text.Json.Nodes.JsonArray
        {
            new System.Text.Json.Nodes.JsonObject { ["url"] = "/" }
        };
        var normalizedJson = root.ToJsonString(new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true
        });

        var fullOutputPath = Path.GetFullPath(outputPath);
        var directory = Path.GetDirectoryName(fullOutputPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllTextAsync(fullOutputPath, normalizedJson + Environment.NewLine);
        Console.WriteLine($"OpenAPI contract exported to {fullOutputPath}");
    }
    finally
    {
        await app.StopAsync();
    }

    return;
}

await app.RunAsync();

static void ValidateCustomerAppBaseUrl(IConfiguration configuration, IHostEnvironment environment)
{
    var raw = configuration["OperatorConsole:CustomerAppBaseUrl"];
    if (string.IsNullOrWhiteSpace(raw) || !Uri.TryCreate(raw, UriKind.Absolute, out var uri))
    {
        throw new InvalidOperationException("OperatorConsole:CustomerAppBaseUrl must be an absolute URL when the operator console is enabled.");
    }

    var loopback = uri.Host is "localhost" or "127.0.0.1" or "::1";
    var devOrTest = environment.IsDevelopment() || string.Equals(environment.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase);
    if (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && loopback && devOrTest))
    {
        throw new InvalidOperationException("OperatorConsole:CustomerAppBaseUrl must be https; http is allowed only for loopback in Development or Testing.");
    }
}

static void ValidateOperatorConsoleBaseUrl(IConfiguration configuration, IHostEnvironment environment)
{
    var raw = configuration["OperatorConsole:BaseUrl"];
    if (string.IsNullOrWhiteSpace(raw) || !Uri.TryCreate(raw, UriKind.Absolute, out var uri))
    {
        throw new InvalidOperationException("OperatorConsole:BaseUrl must be an absolute URL when Athera:Plane=Operator.");
    }

    var loopback = uri.Host is "localhost" or "127.0.0.1" or "::1";
    var devOrTest = environment.IsDevelopment() || string.Equals(environment.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase);
    if (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && loopback && devOrTest))
    {
        throw new InvalidOperationException("OperatorConsole:BaseUrl must be https; http is allowed only for loopback in Development or Testing.");
    }
}

public partial class Program;

