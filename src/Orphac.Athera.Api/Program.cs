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
var openApiIndex = Array.FindIndex(args, a => string.Equals(a, "--export-openapi", StringComparison.OrdinalIgnoreCase));
var isOpenApiMode = openApiIndex >= 0;

var mutatingModeCount = new[] { isMigrateMode, isSeedDemoMode, isProtectTokensMode }.Count(x => x);
if (isProtectTokensMode && (isMigrateMode || isSeedDemoMode))
{
    throw new InvalidOperationException("--protect-identity-tokens must run separately from migration and demo seeding.");
}

if (isOpenApiMode && mutatingModeCount > 0)
{
    throw new InvalidOperationException("--export-openapi cannot be combined with mutating CLI modes.");
}

var builder = WebApplication.CreateBuilder(args);

var connectionKey = (isMigrateMode || isSeedDemoMode || isProtectTokensMode)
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
    options.Cookie.Name = "athera.session";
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
        options.Cookie.Name = "athera.mfa-pending";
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
    options.Cookie.Name = "athera.csrf";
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
builder.Services.AddScoped<TenantOutboxProcessor>();
builder.Services.AddSingleton<ITenantOutboxSignal, TenantOutboxSignal>();
builder.Services.AddHostedService<OutboxBackgroundWorker>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi("v1");

var app = builder.Build();

app.UseExceptionHandler();
app.UseForwardedHeaders();
app.UseAuthentication();
app.UseMiddleware<AssistantRunMiddleware>();
app.UseMiddleware<CsrfProtectionMiddleware>();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi("/openapi/{documentName}.json").AllowAnonymous();
}

app.MapHealthAndAuthEndpoints();
app.MapSecurityAuthEndpoints();
app.MapAccountCredentialEndpoints();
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

var configuredKey = app.Configuration["Security:DocumentDownloadSigningKey"];
byte[] downloadSigningKey;
if (!string.IsNullOrWhiteSpace(configuredKey))
{
    downloadSigningKey = SHA256.HashData(Encoding.UTF8.GetBytes(configuredKey));
}
else if (app.Environment.IsDevelopment() || isOpenApiMode || isMigrateMode || isSeedDemoMode || isProtectTokensMode)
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

public partial class Program;
