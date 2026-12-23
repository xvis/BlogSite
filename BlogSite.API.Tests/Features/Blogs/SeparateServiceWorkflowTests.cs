using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BlogSite.Auth;
using BlogSite.Blogs;
using BlogSite.Search;
using BlogSite.Search.Domain;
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
[NonParallelizable]
public sealed class SeparateServiceWorkflowTests
{
    private static readonly string JwtKey = "SeparateServiceWorkflowSigningKey_AtLeast32Bytes_Long";
    private static readonly string EventKey = "SeparateServiceEventDeliveryKey_AtLeast32Bytes_Long";
    private readonly Dictionary<string, string?> _originalEnvironment = new();

    [Test]
    public async Task AuthToken_AllowsOwnerToCreateSearchUpdateAndDeleteBlog()
    {
        SetEnvironment("ConnectionStrings__Identity", "Server=localhost;Database=unused");
        SetEnvironment("ConnectionStrings__Blogs", "Server=localhost;Database=unused");
        SetEnvironment("ConnectionStrings__Search", "Server=localhost;Database=unused");
        SetEnvironment("Jwt__Key", JwtKey);
        SetEnvironment("Jwt__Issuer", "BlogSite.Tests");
        SetEnvironment("Jwt__Audience", "BlogSite.Tests");
        SetEnvironment("Integration__EventKey", EventKey);

        using var authFactory = new AuthTestFactory();
        using var blogsFactory = new BlogsTestFactory();
        using var searchFactory = new SearchTestFactory();
        using var authClient = authFactory.CreateClient();
        using var blogsClient = blogsFactory.CreateClient();
        using var searchClient = searchFactory.CreateClient();

        var registration = await authClient.PostAsJsonAsync("/api/v1.0/blogsite/user/register",
            new { userName = "writer", email = "writer@example.com", password = "Writer123" });
        Assert.That(registration.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var loginResponse = await authClient.PostAsJsonAsync("/api/v1.0/blogsite/user/login",
            new { email = "writer@example.com", password = "Writer123" });
        Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.That(login, Is.Not.Null);
        blogsClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);

        const string category = "Development and Architecture";
        var article = string.Join(' ', Enumerable.Repeat("article", 1_000));
        const string title = "A sufficiently long service architecture guide";
        var createdResponse = await blogsClient.PostAsJsonAsync(
            $"/api/v1.0/blogsite/user/blogs/add/{Uri.EscapeDataString(title)}",
            new { category, article });
        Assert.That(createdResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var created = await createdResponse.Content.ReadFromJsonAsync<BlogResponse>();
        Assert.That(created, Is.Not.Null);

        await PublishPendingEventsAsync(blogsFactory, searchClient);
        var search = await searchClient.GetFromJsonAsync<BlogResponse[]>(
            $"/api/v1.0/blogsite/blogs/info/{Uri.EscapeDataString(category)}");
        Assert.That(search, Has.Length.EqualTo(1));

        var updatedTitle = "An updated service architecture guide for owners";
        var update = await blogsClient.PutAsJsonAsync(
            $"/api/v1.0/blogsite/user/blogs/update/{created!.Id}",
            new { title = updatedTitle, category, article });
        Assert.That(update.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await PublishPendingEventsAsync(blogsFactory, searchClient);
        var updatedSearch = await searchClient.GetFromJsonAsync<BlogResponse[]>(
            $"/api/v1.0/blogsite/blogs/info/{Uri.EscapeDataString(category)}");
        Assert.That(updatedSearch![0].Title, Is.EqualTo(updatedTitle));

        var ownBlogs = await blogsClient.GetFromJsonAsync<BlogResponse[]>("/api/v1.0/blogsite/user/getall");
        Assert.That(ownBlogs, Has.Length.EqualTo(1));
        Assert.That(ownBlogs![0].Title, Is.EqualTo(updatedTitle));

        var delete = await blogsClient.DeleteAsync(
            $"/api/v1.0/blogsite/user/delete/{Uri.EscapeDataString(updatedTitle)}");
        Assert.That(delete.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        await PublishPendingEventsAsync(blogsFactory, searchClient);
        Assert.That(await searchClient.GetFromJsonAsync<BlogResponse[]>(
            $"/api/v1.0/blogsite/blogs/info/{Uri.EscapeDataString(category)}"), Is.Empty);
        Assert.That(await blogsClient.GetFromJsonAsync<BlogResponse[]>("/api/v1.0/blogsite/user/getall"), Is.Empty);

        await using var scope = blogsFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BlogsDbContext>();
        Assert.That(await db.BlogChangeEvents.CountAsync(), Is.EqualTo(3));
    }

    [SetUp]
    public void SaveEnvironment()
    {
        foreach (var name in new[]
        {
            "ASPNETCORE_ENVIRONMENT", "ConnectionStrings__Identity", "ConnectionStrings__Blogs",
            "ConnectionStrings__Search", "Jwt__Key", "Jwt__Issuer", "Jwt__Audience", "Integration__EventKey"
        })
        {
            _originalEnvironment[name] = Environment.GetEnvironmentVariable(name);
        }
    }

    [TearDown]
    public void RestoreEnvironment()
    {
        foreach (var (name, value) in _originalEnvironment)
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }

    private static void SetEnvironment(string name, string value) => Environment.SetEnvironmentVariable(name, value);

    private static async Task PublishPendingEventsAsync(BlogsTestFactory factory, HttpClient searchClient)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BlogsDbContext>();
        var events = await db.BlogChangeEvents.OrderBy(item => item.Id).ToListAsync();
        foreach (var blogEvent in events)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/internal/events")
            {
                Content = JsonContent.Create(new BlogIntegrationEvent(blogEvent.Id, blogEvent.BlogId,
                    blogEvent.EventType, blogEvent.Payload, blogEvent.OccurredAt))
            };
            request.Headers.Add("X-Blog-Event-Key", EventKey);
            var response = await searchClient.SendAsync(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }
    }

    private sealed record LoginResponse(string AccessToken);
    private sealed record BlogResponse(int Id, string Title, string Category, string Article, string AuthorName, DateTimeOffset CreatedAt);

    private sealed class AuthTestFactory : WebApplicationFactory<AuthWebHost>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            var databaseName = $"AuthWorkflow_{Guid.NewGuid():N}";
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<AuthDbContext>();
                services.RemoveAll<DbContextOptions<AuthDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AuthDbContext>>();
                services.AddDbContext<AuthDbContext>(options => options.UseInMemoryDatabase(databaseName));
            });
        }
    }

    private sealed class BlogsTestFactory : WebApplicationFactory<BlogsWebHost>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            var databaseName = $"BlogsWorkflow_{Guid.NewGuid():N}";
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<BlogsDbContext>();
                services.RemoveAll<DbContextOptions<BlogsDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<BlogsDbContext>>();
                services.AddDbContext<BlogsDbContext>(options => options
                    .UseInMemoryDatabase(databaseName)
                    .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
            });
        }
    }

    private sealed class SearchTestFactory : WebApplicationFactory<SearchWebHost>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            var databaseName = $"SearchWorkflow_{Guid.NewGuid():N}";
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<SearchDbContext>();
                services.RemoveAll<DbContextOptions<SearchDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<SearchDbContext>>();
                services.AddDbContext<SearchDbContext>(options => options.UseInMemoryDatabase(databaseName));
            });
        }
    }
}
