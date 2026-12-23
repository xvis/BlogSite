using System.Text;
using System.Threading.RateLimiting;
using BlogSite.API.Api.Configuration;
using BlogSite.API.Data;
using BlogSite.API.Domain.Users;
using BlogSite.API.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace BlogSite.API.Api.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBlogSiteServices(
        this IServiceCollection services,
        IConfiguration configuration,
        ServiceRole serviceRole)
    {
        services.AddOpenApi();
        services.AddBlogSitePersistence(configuration, serviceRole);

        if (serviceRole.ServesBlogs())
        {
            services.AddHostedService<SqlServerBackupService>();
        }

        if (serviceRole.ServesAuth())
        {
            services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
            })
                .AddEntityFrameworkStores<BlogSiteDbContext>()
                .AddSignInManager();
        }

        services.AddJwtAuthentication(configuration);
        services.AddRateLimiting(configuration);
        services.AddBlogSiteCors();
        return services;
    }

    private static IServiceCollection AddBlogSitePersistence(
        this IServiceCollection services,
        IConfiguration configuration,
        ServiceRole serviceRole)
    {
        var connectionName = serviceRole.GetConnectionStringName();
        var connectionString = configuration.GetConnectionString(connectionName)
            ?? configuration.GetConnectionString("BlogSite")
            ?? throw new InvalidOperationException($"Connection string '{connectionName}' is not configured.");

        services.AddDbContext<BlogSiteDbContext>(options => options.UseSqlServer(connectionString));
        return services;
    }

    private static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtKey = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("JWT signing key is not configured. Set it with .NET User Secrets locally or a secret environment variable in production.");
        if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
        {
            throw new InvalidOperationException("JWT signing key must be at least 32 bytes.");
        }

        var jwtIssuer = configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException("JWT issuer is not configured.");
        var jwtAudience = configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException("JWT audience is not configured.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtIssuer,
                    ValidateAudience = true,
                    ValidAudience = jwtAudience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });
        services.AddAuthorization();
        return services;
    }

    private static IServiceCollection AddRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = configuration.GetValue("RateLimiting:PermitLimit", 120),
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
        });
        return services;
    }

    private static IServiceCollection AddBlogSiteCors(this IServiceCollection services)
    {
        services.AddCors(options => options.AddPolicy("BlogSite.Web", policy =>
            policy.WithOrigins("http://localhost:4200", "http://127.0.0.1:4200")
                .AllowAnyHeader()
                .AllowAnyMethod()));
        return services;
    }
}
