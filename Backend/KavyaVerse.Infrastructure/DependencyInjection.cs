using KavyaVerse.Application.Interfaces;
using KavyaVerse.Core.Entities;
using KavyaVerse.Infrastructure.Persistence;
using KavyaVerse.Infrastructure.Security;
using KavyaVerse.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace KavyaVerse.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        var (connectionString, isPostgres) = ResolveDatabaseConnection(configuration);

        services.AddDbContext<KavyaVerseDbContext>(options =>
        {
            if (isPostgres)
            {
                options.UseNpgsql(
                    connectionString,
                    npgsqlOptions =>
                    {
                        npgsqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                    });
            }
            else
            {
                options.UseSqlServer(
                    connectionString,
                    sqlOptions =>
                    {
                        sqlOptions.MigrationsAssembly(typeof(KavyaVerseDbContext).Assembly.FullName);
                        sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                    });
            }
        });

        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength = 8;

            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;
        })
        .AddEntityFrameworkStores<KavyaVerseDbContext>()
        .AddDefaultTokenProviders();

        services.AddHttpClient();
        services.AddSingleton<IAppFileStorage, HybridBlobFileStorage>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAvatarStorageService, AvatarStorageService>();
        services.AddScoped<IEmailService, DevEmailService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<IPoemService, PoemService>();
        services.AddScoped<IFileUploadService, FileUploadService>();
        services.AddScoped<IAccessRequestService, AccessRequestService>();
        services.AddScoped<ISocialService, SocialService>();
        services.AddScoped<IAdminService, AdminService>();

        return services;
    }

    private static (string ConnectionString, bool IsPostgres) ResolveDatabaseConnection(IConfiguration configuration)
    {
        var defaultConn = configuration.GetConnectionString("DefaultConnection");
        var pgEnvConn = configuration["DATABASE_URL"]
            ?? configuration["POSTGRES_URL"]
            ?? configuration["POSTGRES_PRISMA_URL"]
            ?? Environment.GetEnvironmentVariable("DATABASE_URL")
            ?? Environment.GetEnvironmentVariable("POSTGRES_URL");

        var isDefaultLocalTemplate = string.IsNullOrWhiteSpace(defaultConn)
            || defaultConn.Contains("Database=KavyaVerseDb", StringComparison.OrdinalIgnoreCase);

        var raw = !isDefaultLocalTemplate
            ? defaultConn!
            : (!string.IsNullOrWhiteSpace(pgEnvConn) ? pgEnvConn : defaultConn);

        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new InvalidOperationException("Database connection string is not configured.");
        }

        if (raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return (BuildNpgsqlFromUri(raw), true);
        }

        if (raw.Contains("Host=", StringComparison.OrdinalIgnoreCase)
            && !raw.Contains("MSSQLLocalDB", StringComparison.OrdinalIgnoreCase))
        {
            return (raw, true);
        }

        return (raw, false);
    }

    private static string BuildNpgsqlFromUri(string databaseUri)
    {
        var uri = new Uri(databaseUri);
        var userInfoParts = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = userInfoParts.Length > 0 ? Uri.UnescapeDataString(userInfoParts[0]) : string.Empty,
            Password = userInfoParts.Length > 1 ? Uri.UnescapeDataString(userInfoParts[1]) : string.Empty,
            SslMode = SslMode.Require,
            Pooling = true,
            MaxPoolSize = 15,
            Timeout = 15
        };

        return builder.ConnectionString;
    }
}
