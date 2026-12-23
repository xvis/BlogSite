using System.Net;
using BlogSite.Blogs;
using BlogSite.Blogs.Application;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;

namespace BlogSite.API.Tests.Features.Blogs;

[TestFixture]
public sealed class DedicatedBlogServiceTests
{
    [Test]
    public async Task CreateSearchUpdateAndDelete_UseTheBlogsApplicationLayer()
    {
        var options = new DbContextOptionsBuilder<BlogsDbContext>()
            .UseInMemoryDatabase($"BlogServiceTests_{Guid.NewGuid():N}")
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        await using var db = new BlogsDbContext(options);
        var commands = new BlogCommandHandler(db);
        var queries = new BlogQueryHandler(db);

        var article = string.Join(' ', Enumerable.Repeat("article", 1_000));
        var (created, createError) = await commands.CreateAsync(new CreateBlogCommand(
            "A sufficiently long assessment blog title",
            "Development and Architecture",
            article,
            "writer-id",
            "writer"), CancellationToken.None);

        Assert.That(createError, Is.Empty);
        Assert.That(created, Is.Not.Null);

        var search = await queries.SearchAsync(new SearchBlogsQuery("Development and Architecture", null, null, "reader-id"), CancellationToken.None);
        Assert.That(search, Has.Length.EqualTo(1));

        var (updated, updateError) = await commands.UpdateAsync(new UpdateBlogCommand(
            created!.Id,
            "An updated sufficiently long assessment blog title",
            "Development and Architecture",
            article,
            "writer-id"), CancellationToken.None);
        Assert.That(updateError, Is.Empty);
        Assert.That(updated!.Title, Does.StartWith("An updated"));

        var (deleted, deleteError) = await commands.DeleteAsync(new DeleteBlogCommand(updated.Title, "writer-id"), CancellationToken.None);
        Assert.That(deleteError, Is.Empty);
        Assert.That(deleted, Is.True);
        Assert.That(await db.BlogChangeEvents.CountAsync(), Is.EqualTo(3));
    }

    [Test]
    public async Task UpdateOrDeleteForAnotherOwner_ReturnsNotFound()
    {
        var options = new DbContextOptionsBuilder<BlogsDbContext>()
            .UseInMemoryDatabase($"BlogOwnershipTests_{Guid.NewGuid():N}")
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        await using var db = new BlogsDbContext(options);
        var commands = new BlogCommandHandler(db);

        var article = string.Join(' ', Enumerable.Repeat("article", 1_000));
        var (created, _) = await commands.CreateAsync(new CreateBlogCommand(
            "A sufficiently long assessment blog title",
            "Development and Architecture",
            article,
            "writer-id",
            "writer"), CancellationToken.None);

        var (_, updateError) = await commands.UpdateAsync(new UpdateBlogCommand(
            created!.Id,
            "A sufficiently long updated assessment blog title",
            "Development and Architecture",
            article,
            "reader-id"), CancellationToken.None);
        var (_, deleteError) = await commands.DeleteAsync(new DeleteBlogCommand(created.Title, "reader-id"), CancellationToken.None);

        Assert.That(updateError, Is.EqualTo("NOT_FOUND"));
        Assert.That(deleteError, Is.EqualTo("NOT_FOUND"));
    }

    [Test]
    public async Task DedicatedBlogsEndpoints_ExposeHealthSearchAndAuthBoundaries()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("ConnectionStrings__Blogs", "Server=localhost;Database=unused");
        Environment.SetEnvironmentVariable("Jwt__Key", "DedicatedBlogsTestSigningKeyAtLeast32Bytes_Long");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "BlogSite.API");
        Environment.SetEnvironmentVariable("Jwt__Audience", "BlogSite.Web");

        using var factory = new BlogsTestFactory();
        using var client = factory.CreateClient();

        Assert.That((await client.GetAsync("/health")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await client.GetAsync("/api/v1.0/blogsite/blogs")).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await client.GetAsync("/api/v1.0/blogsite/user/getall")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    private sealed class BlogsTestFactory : WebApplicationFactory<BlogsWebHost>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            var databaseName = $"BlogsTests_{Guid.NewGuid():N}";
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<BlogsDbContext>();
                services.RemoveAll<DbContextOptions<BlogsDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<BlogsDbContext>>();
                services.AddDbContext<BlogsDbContext>(options =>
                    options.UseInMemoryDatabase(databaseName));
            });
        }
    }
}
