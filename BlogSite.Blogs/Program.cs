using System.Text;
using System.Threading.RateLimiting;
using BlogSite.Blogs.Application;
using BlogSite.Blogs.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace BlogSite.Blogs;

public sealed class BlogsWebHost
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        var connectionString = builder.Configuration.GetConnectionString("Blogs")
            ?? throw new InvalidOperationException("Connection string 'Blogs' is not configured.");
        var jwtKey = builder.Configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is not configured.");
        if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
            throw new InvalidOperationException("JWT signing key must be at least 32 bytes.");

        builder.Services.AddOpenApi();
        builder.Services.AddDbContext<BlogsDbContext>(options => options.UseSqlServer(connectionString));
        builder.Services.AddScoped<BlogCommandHandler>();
        builder.Services.AddScoped<BlogQueryHandler>();
        builder.Services.AddHostedService<SqlServerBackupService>();
        var searchAddress = builder.Configuration["SearchService:BaseAddress"];
        if (Uri.TryCreate(searchAddress, UriKind.Absolute, out var searchUri) &&
            !string.IsNullOrWhiteSpace(builder.Configuration["Integration:EventKey"]))
        {
            builder.Services.AddHttpClient("SearchService", client =>
            {
                client.BaseAddress = searchUri;
                client.Timeout = TimeSpan.FromSeconds(10);
            });
            builder.Services.AddHostedService<BlogSearchOutboxPublisher>();
        }
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options => options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = builder.Configuration["Jwt:Audience"],
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            });
        builder.Services.AddAuthorization();
        builder.Services.AddHealthChecks();
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
        });

        var app = builder.Build();
        app.MapOpenApi();
        if (!app.Environment.IsEnvironment("Testing"))
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<BlogsDbContext>().Database.MigrateAsync();
        }
        app.Use(async (context, next) =>
        {
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["X-Frame-Options"] = "DENY";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            await next();
        });
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapBlogEndpoints();
        app.MapHealthChecks("/healthz/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/healthz/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions { Predicate = _ => true });
        app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
        await app.RunAsync();
    }
}
