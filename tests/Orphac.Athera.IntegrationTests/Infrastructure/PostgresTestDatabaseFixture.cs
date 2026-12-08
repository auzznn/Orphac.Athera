using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.IntegrationTests.Infrastructure;

public sealed class PostgresTestDatabaseFixture : IAsyncLifetime
{
    public const string DefaultMigratorPassword = "athera_dev_local_migrator_pw";
    public const string DefaultAppPassword = "athera_dev_local_app_pw";
    public const string DefaultOperatorPassword = "athera_dev_local_operator_pw";

    private static readonly string TemplateDatabaseName = $"athera_tpl_{Guid.NewGuid():N}";
    private static readonly SemaphoreSlim TemplateInitializationSemaphore = new(1, 1);
    private static Task? _templateInitializationTask;
    private static bool _templateExitHandlerRegistered;

    private readonly string _adminConnectionString;
    private WebApplicationFactory<Program>? _userSeedingFactory;
    private readonly SemaphoreSlim _userSeedingFactoryLock = new(1, 1);

    public string DatabaseName { get; } = $"athera_test_{Guid.NewGuid():N}";
    public string MigratorConnectionString { get; private set; } = string.Empty;
    public string RuntimeConnectionString { get; private set; } = string.Empty;
    public string OperatorConnectionString { get; private set; } = string.Empty;

    public PostgresTestDatabaseFixture()
    {
        _adminConnectionString = Environment.GetEnvironmentVariable("ATHERA_TEST_PG_ADMIN")
            ?? "Host=127.0.0.1;Port=55433;Username=athera_dev_admin;Password=athera_dev_local_admin_pw;Database=athera_dev";
        TestDataProtection.Shared.Value.ApplyEnvironment();
    }

    public Task InitializeAsync() => InitializeAsync(null);

    public async Task InitializeAsync(string? targetMigration)
    {
        await using var adminConn = new NpgsqlConnection(_adminConnectionString);
        await adminConn.OpenAsync();

        await EnsureRoleExistsAsync(adminConn, "athera_migrator", DefaultMigratorPassword);
        await EnsureRoleExistsAsync(adminConn, "athera_app", DefaultAppPassword);
        await EnsureRoleExistsAsync(adminConn, "athera_operator", DefaultOperatorPassword);

        if (targetMigration is null)
        {
            await EnsureTemplateDatabaseAsync(_adminConnectionString);
            await using var createDb = adminConn.CreateCommand();
            createDb.CommandTimeout = 180;
            createDb.CommandText = $"""
                CREATE DATABASE "{DatabaseName}" TEMPLATE "{TemplateDatabaseName}" OWNER athera_migrator;
                REVOKE ALL ON DATABASE "{DatabaseName}" FROM PUBLIC;
                GRANT CONNECT, CREATE ON DATABASE "{DatabaseName}" TO athera_migrator;
                GRANT CONNECT ON DATABASE "{DatabaseName}" TO athera_app;
                GRANT CONNECT ON DATABASE "{DatabaseName}" TO athera_operator;
                """;
            await createDb.ExecuteNonQueryAsync();
        }
        else
        {
            await using var createDb = adminConn.CreateCommand();
            createDb.CommandTimeout = 180;
            createDb.CommandText = $"""
                CREATE DATABASE "{DatabaseName}" OWNER athera_migrator;
                REVOKE ALL ON DATABASE "{DatabaseName}" FROM PUBLIC;
                GRANT CONNECT, CREATE ON DATABASE "{DatabaseName}" TO athera_migrator;
                GRANT CONNECT ON DATABASE "{DatabaseName}" TO athera_app;
                GRANT CONNECT ON DATABASE "{DatabaseName}" TO athera_operator;
                """;
            await createDb.ExecuteNonQueryAsync();
        }

        var builder = new NpgsqlConnectionStringBuilder(_adminConnectionString)
        {
            Database = DatabaseName,
            Username = "athera_migrator",
            Password = DefaultMigratorPassword,
            Pooling = true
        };
        MigratorConnectionString = builder.ConnectionString;

        var appBuilder = new NpgsqlConnectionStringBuilder(_adminConnectionString)
        {
            Database = DatabaseName,
            Username = "athera_app",
            Password = DefaultAppPassword,
            Pooling = true,
            MaxPoolSize = 8
        };
        RuntimeConnectionString = appBuilder.ConnectionString;

        var operatorBuilder = new NpgsqlConnectionStringBuilder(_adminConnectionString)
        {
            Database = DatabaseName,
            Username = "athera_operator",
            Password = DefaultOperatorPassword,
            Pooling = true,
            MaxPoolSize = 8
        };
        OperatorConnectionString = operatorBuilder.ConnectionString;

        if (targetMigration is not null)
        {
            await using var db = CreateMigratorDbContext();
            await db.Database.MigrateAsync(targetMigration);
        }
    }

    public AtheraDbContext CreateMigratorDbContext() =>
        CreateMigratorDbContext(MigratorConnectionString);

    private static AtheraDbContext CreateMigratorDbContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<AtheraDbContext>()
            .UseAtheraNpgsql(connectionString)
            .Options;
        return new AtheraDbContext(options);
    }

    public WebApplicationFactory<Program> CreateApiFactory(Action<IServiceCollection>? configureServices = null, string environment = "Testing", bool? devConsoleEnabled = null, IReadOnlyDictionary<string, string?>? additionalSettings = null)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, config) =>
            {
                var settings = new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Runtime"] = RuntimeConnectionString,
                    ["ConnectionStrings:Migrator"] = MigratorConnectionString,
                    ["Security:AllowedBrowserOrigins:0"] = "http://127.0.0.1:3200",
                    ["Security:AllowedBrowserOrigins:1"] = "http://localhost",
                    ["Security:DocumentDownloadSigningKey"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32))
                };
                if (devConsoleEnabled.HasValue)
                {
                    settings["DevConsole:Enabled"] = devConsoleEnabled.Value ? "true" : "false";
                }
                if (additionalSettings is not null)
                {
                    foreach (var (key, value) in additionalSettings)
                    {
                        settings[key] = value;
                    }
                }
                TestDataProtection.Shared.Value.AddTo(settings);
                config.AddInMemoryCollection(settings);
            });

            if (configureServices is not null)
            {
                builder.ConfigureServices(configureServices);
            }
        });
    }

    public WebApplicationFactory<Program> CreateDevConsoleApiFactory(bool enabled = true, string environment = "Development") =>
        CreateApiFactory(environment: environment, devConsoleEnabled: enabled);

    public WebApplicationFactory<Program> CreateOperatorPlaneFactory(string environment = "Testing", Action<IServiceCollection>? configureServices = null, IReadOnlyDictionary<string, string?>? additionalSettings = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Athera:Plane"] = "Operator",
            ["ConnectionStrings:Operator"] = OperatorConnectionString,
            ["OperatorConsole:BaseUrl"] = "http://127.0.0.1:3300",
            ["OperatorConsole:CustomerAppBaseUrl"] = "http://127.0.0.1:3200"
        };
        if (additionalSettings is not null)
        {
            foreach (var (key, value) in additionalSettings)
            {
                settings[key] = value;
            }
        }

        return CreateApiFactory(
            configureServices: services =>
            {
                services.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter, LoopbackRemoteIpStartupFilter>();
                configureServices?.Invoke(services);
            },
            environment: environment,
            additionalSettings: settings);
    }

    public async Task<(Guid UserId, string Email, string Password)> CreateTestUserAsync(
        string email,
        string displayName,
        string password,
        bool isActive = true)
    {
        WebApplicationFactory<Program> factory;
        await _userSeedingFactoryLock.WaitAsync();
        try
        {
            _userSeedingFactory ??= CreateApiFactory();
            factory = _userSeedingFactory;
        }
        finally
        {
            _userSeedingFactoryLock.Release();
        }

        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await using var db = CreateMigratorDbContext();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        var identityResult = await userManager.CreateAsync(user, password);
        if (!identityResult.Succeeded)
        {
            throw new InvalidOperationException(string.Join("; ", identityResult.Errors.Select(e => e.Description)));
        }

        var now = DateTimeOffset.UtcNow;
        var account = UserAccount.Create(user.Id, displayName, "id-ID", now);
        if (!isActive)
        {
            account.Deactivate(now);
        }

        db.UserAccounts.Add(account);
        await db.SaveChangesAsync();

        return (user.Id, email, password);
    }

    public async Task DisposeAsync()
    {
        _userSeedingFactory?.Dispose();
        NpgsqlConnection.ClearAllPools();

        await using var adminConn = new NpgsqlConnection(_adminConnectionString);
        await adminConn.OpenAsync();

        await using var terminate = adminConn.CreateCommand();
        terminate.CommandText = """
            SELECT pg_terminate_backend(pid)
            FROM pg_stat_activity
            WHERE datname = @db AND pid <> pg_backend_pid();
            """;
        terminate.Parameters.AddWithValue("db", DatabaseName);
        await terminate.ExecuteNonQueryAsync();

        await using var dropDb = adminConn.CreateCommand();
        dropDb.CommandTimeout = 180;
        dropDb.CommandText = $"DROP DATABASE IF EXISTS \"{DatabaseName}\" WITH (FORCE);";
        await dropDb.ExecuteNonQueryAsync();
    }

    private static async Task EnsureRoleExistsAsync(NpgsqlConnection adminConn, string roleName, string password)
    {
        await using var cmd = adminConn.CreateCommand();
        cmd.CommandText = $"""
            DO $$
            BEGIN
              IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = '{roleName}') THEN
                CREATE ROLE {roleName} LOGIN PASSWORD '{password}' NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS;
              END IF;
            END $$;
            """;
        try
        {
            await cmd.ExecuteNonQueryAsync();
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.DuplicateObject
            || (ex.SqlState == PostgresErrorCodes.UniqueViolation && ex.ConstraintName == "pg_authid_rolname_index"))
        {
        }
    }

    private static async Task EnsureTemplateDatabaseAsync(string adminConnectionString)
    {
        Task initializationTask;
        await TemplateInitializationSemaphore.WaitAsync();
        try
        {
            if (_templateInitializationTask is null)
            {
                RegisterTemplateExitHandler(adminConnectionString);
                _templateInitializationTask = CreateTemplateDatabaseAsync(adminConnectionString);
            }

            initializationTask = _templateInitializationTask;
        }
        finally
        {
            TemplateInitializationSemaphore.Release();
        }

        await initializationTask;
    }

    private static async Task CreateTemplateDatabaseAsync(string adminConnectionString)
    {
        await using var adminConn = new NpgsqlConnection(adminConnectionString);
        await adminConn.OpenAsync();
        await EnsureRoleExistsAsync(adminConn, "athera_migrator", DefaultMigratorPassword);
        await EnsureRoleExistsAsync(adminConn, "athera_app", DefaultAppPassword);
        await EnsureRoleExistsAsync(adminConn, "athera_operator", DefaultOperatorPassword);

        await using (var createDb = adminConn.CreateCommand())
        {
            createDb.CommandTimeout = 180;
            createDb.CommandText = $"""
                CREATE DATABASE "{TemplateDatabaseName}" OWNER athera_migrator;
                REVOKE ALL ON DATABASE "{TemplateDatabaseName}" FROM PUBLIC;
                GRANT CONNECT, CREATE ON DATABASE "{TemplateDatabaseName}" TO athera_migrator;
                GRANT CONNECT ON DATABASE "{TemplateDatabaseName}" TO athera_app;
                GRANT CONNECT ON DATABASE "{TemplateDatabaseName}" TO athera_operator;
                """;
            await createDb.ExecuteNonQueryAsync();
        }

        var migratorConnectionString = new NpgsqlConnectionStringBuilder(adminConnectionString)
        {
            Database = TemplateDatabaseName,
            Username = "athera_migrator",
            Password = DefaultMigratorPassword,
            Pooling = true
        }.ConnectionString;
        var runtimeConnectionString = new NpgsqlConnectionStringBuilder(adminConnectionString)
        {
            Database = TemplateDatabaseName,
            Username = "athera_app",
            Password = DefaultAppPassword,
            Pooling = true,
            MaxPoolSize = 8
        }.ConnectionString;

        await using (var db = CreateMigratorDbContext(migratorConnectionString))
        {
            await db.Database.MigrateAsync();
        }

        ClearConnectionPool(migratorConnectionString);
        ClearConnectionPool(runtimeConnectionString);
    }

    private static void RegisterTemplateExitHandler(string adminConnectionString)
    {
        if (_templateExitHandlerRegistered)
        {
            return;
        }

        _templateExitHandlerRegistered = true;
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            try
            {
                using var adminConn = new NpgsqlConnection(adminConnectionString);
                adminConn.Open();
                using var dropDb = adminConn.CreateCommand();
                dropDb.CommandTimeout = 180;
                dropDb.CommandText = $"DROP DATABASE IF EXISTS \"{TemplateDatabaseName}\" WITH (FORCE);";
                dropDb.ExecuteNonQuery();
            }
            catch
            {
            }
        };
    }

    private static void ClearConnectionPool(string connectionString)
    {
        using var connection = new NpgsqlConnection(connectionString);
        NpgsqlConnection.ClearPool(connection);
    }
}

/// <summary>
/// Test-only transport shim: the in-memory TestServer has no socket peer, so
/// RemoteIpAddress is null and the S51 operator access gate would deny every
/// request with a bare 404. Real Kestrel TCP transports always set the address;
/// this filter emulates that loopback peer before any middleware runs.
/// </summary>
internal sealed class LoopbackRemoteIpStartupFilter : Microsoft.AspNetCore.Hosting.IStartupFilter
{
    public Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> Configure(Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> next) => app =>
    {
        app.Use(following => async context =>
        {
            context.Connection.RemoteIpAddress ??= System.Net.IPAddress.Loopback;
            await following(context);
        });
        next(app);
    };
}
