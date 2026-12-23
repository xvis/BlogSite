using BlogSite.API.Api.Configuration;
using BlogSite.API.Api.Middleware;
using BlogSite.API.Data;
using BlogSite.API.Features.Auth;
using BlogSite.API.Features.Blogs;
using Microsoft.EntityFrameworkCore;

namespace BlogSite.API.Api.DependencyInjection;

public static class WebApplicationExtensions
{
    public static async Task ApplyDatabaseMigrationsAsync(
        this WebApplication app,
        CancellationToken cancellationToken = default)
    {
        if (app.Environment.IsEnvironment("Testing"))
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BlogSiteDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);
    }

    public static WebApplication UseBlogSitePipeline(this WebApplication app)
    {
        app.MapOpenApi();
        app.UseHttpsRedirection();
        app.UseCors("BlogSite.Web");
        app.UseRateLimiter();
        app.UseMiddleware<ExceptionHandlingMiddleware>();
        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    public static WebApplication MapBlogSiteEndpoints(this WebApplication app, ServiceRole serviceRole)
    {
        if (serviceRole.ServesAuth())
        {
            app.MapAuthEndpoints();
        }

        if (serviceRole.ServesBlogs())
        {
            app.MapBlogEndpoints();
        }

        app.MapGet("/health", () => Results.Ok(new { status = "healthy" }))
            .WithName("HealthCheck")
            .WithTags("Operations");
        return app;
    }
}
