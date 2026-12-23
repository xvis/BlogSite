using BlogSite.API.Data;
using BlogSite.API.Domain.Users;
using BlogSite.API.Features.Auth;
using BlogSite.API.Features.Blogs;
using BlogSite.API.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var serviceRole = builder.Configuration["ServiceRole"] ?? "All";
var servesIdentity = serviceRole.Equals("Auth", StringComparison.OrdinalIgnoreCase)
    || serviceRole.Equals("All", StringComparison.OrdinalIgnoreCase);
var servesBlogs = serviceRole.Equals("Blogs", StringComparison.OrdinalIgnoreCase)
    || serviceRole.Equals("All", StringComparison.OrdinalIgnoreCase);
if (!servesIdentity && !servesBlogs)
{
    throw new InvalidOperationException("ServiceRole must be 'Auth', 'Blogs', or 'All'.");
}

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var connectionName = serviceRole.Equals("Auth", StringComparison.OrdinalIgnoreCase)
    ? "Identity"
    : serviceRole.Equals("Blogs", StringComparison.OrdinalIgnoreCase) ? "Blogs" : "BlogSite";
var connectionString = builder.Configuration.GetConnectionString(connectionName)
    ?? builder.Configuration.GetConnectionString("BlogSite")
    ?? throw new InvalidOperationException($"Connection string '{connectionName}' is not configured.");

builder.Services.AddDbContext<BlogSiteDbContext>(options => options.UseSqlServer(connectionString));
if (servesBlogs)
{
    builder.Services.AddHostedService<SqlServerBackupService>();
}

if (servesIdentity)
{
    builder.Services.AddIdentityCore<ApplicationUser>(options =>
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

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT signing key is not configured. Set it with .NET User Secrets locally or a secret environment variable in production.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException("JWT signing key must be at least 32 bytes.");
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT issuer is not configured.");
var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT audience is not configured.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Configuration.GetValue("RateLimiting:PermitLimit", 120),
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});
builder.Services.AddCors(options => options.AddPolicy("BlogSite.Web", policy =>
    policy.WithOrigins("http://localhost:4200", "http://127.0.0.1:4200")
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

if (!app.Environment.IsEnvironment("Testing"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<BlogSiteDbContext>();
    await dbContext.Database.MigrateAsync();
}

// Publish the OpenAPI contract in every environment through the gateway.
app.MapOpenApi();

app.UseHttpsRedirection();
app.UseCors("BlogSite.Web");
app.UseRateLimiter();
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception exception)
    {
        BlogSiteLog.RequestFailed(app.Logger, exception,
            context.Request.Method, context.Request.Path, context.TraceIdentifier);
        if (!context.Response.HasStarted)
        {
            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new
            {
                title = "An unexpected error occurred.",
                status = StatusCodes.Status500InternalServerError,
                traceId = context.TraceIdentifier
            });
        }
    }
});
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        return Task.CompletedTask;
    });
    await next();
});
app.UseAuthentication();
app.UseAuthorization();

if (servesIdentity)
{
    app.MapAuthEndpoints();
}
if (servesBlogs)
{
    app.MapBlogEndpoints();
}
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }))
    .WithName("HealthCheck")
    .WithTags("Operations");

app.Run();

public partial class Program { }
