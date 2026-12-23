using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BlogSite.API.Data;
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
public sealed class BlogEndpointsIntegrationTests
{
    private TestApiFactory _factory = null!;
    private HttpClient _client = null!;
    private Dictionary<string, string?> _originalEnvironment = null!;

    [SetUp]
    public async Task SetUp()
    {
        _originalEnvironment = new Dictionary<string, string?>
        {
            ["ConnectionStrings__BlogSite"] = Environment.GetEnvironmentVariable("ConnectionStrings__BlogSite"),
            ["Jwt__Key"] = Environment.GetEnvironmentVariable("Jwt__Key"),
            ["Jwt__Issuer"] = Environment.GetEnvironmentVariable("Jwt__Issuer"),
            ["Jwt__Audience"] = Environment.GetEnvironmentVariable("Jwt__Audience"),
            ["ServiceRole"] = Environment.GetEnvironmentVariable("ServiceRole")
        };
        Environment.SetEnvironmentVariable("ConnectionStrings__BlogSite", "Server=(local);Database=BlogSiteTests;User Id=test;Password=test12345");
        Environment.SetEnvironmentVariable("Jwt__Key", "IntegrationTestSigningKey_AtLeast32Bytes_LongEnough_2026");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "BlogSite.Tests");
        Environment.SetEnvironmentVariable("Jwt__Audience", "BlogSite.Tests");
        Environment.SetEnvironmentVariable("ServiceRole", "All");
        _factory = new TestApiFactory();
        _client = _factory.CreateClient();
        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BlogSiteDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }

    [TearDown]
    public void TearDown()
    {
        _client?.Dispose();
        _factory?.Dispose();
        foreach (var (name, value) in _originalEnvironment)
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }

    [Test]
    public async Task BlogLifecycle_EnforcesAuthOwnershipAndSearchFilters()
    {
        var health = await _client.GetAsync("/health");
        Assert.That(health.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var invalidRegistration = await _client.PostAsJsonAsync(
            "/api/v1.0/blogsite/user/register",
            new { userName = "", email = "invalid", password = "short" });
        Assert.That(invalidRegistration.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        await RegisterAsync("writer", "writer@example.com", "Writer123");
        await RegisterAsync("reader", "reader@example.com", "Reader123");

        var invalidLogin = await _client.PostAsJsonAsync(
            "/api/v1.0/blogsite/user/login",
            new { email = "writer@example.com", password = "wrong-password" });
        Assert.That(invalidLogin.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        var writerToken = await LoginAsync("writer@example.com", "Writer123");
        var readerToken = await LoginAsync("reader@example.com", "Reader123");
        var title = "A thoughtful guide to secure software design";
        var category = "Development and Architecture";
        var article = string.Join(' ', Enumerable.Repeat("article", 1_000));
        var payload = new { category, article };

        var anonymousCreate = await _client.PostAsJsonAsync(
            $"/api/v1.0/blogsite/user/blogs/add/{Uri.EscapeDataString(title)}",
            payload);
        Assert.That(anonymousCreate.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", writerToken);
        var invalidCreate = await _client.PostAsJsonAsync(
            $"/api/v1.0/blogsite/user/blogs/add/{Uri.EscapeDataString("Too short")}",
            new { category = "Short", article = "few words" });
        Assert.That(invalidCreate.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        var createdResponse = await _client.PostAsJsonAsync(
            $"/api/v1.0/blogsite/user/blogs/add/{Uri.EscapeDataString(title)}",
            payload);
        Assert.That(createdResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var created = await createdResponse.Content.ReadFromJsonAsync<BlogResponse>();
        Assert.That(created, Is.Not.Null);
        Assert.That(created!.AuthorName, Is.EqualTo("writer"));
        Assert.That(created.CreatedAt, Is.Not.EqualTo(default(DateTimeOffset)));

        var ownBlogs = await _client.GetFromJsonAsync<BlogResponse[]>("/api/v1.0/blogsite/user/getall");
        Assert.That(ownBlogs, Has.Length.EqualTo(1));

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readerToken);
        var categoryResults = await _client.GetFromJsonAsync<BlogResponse[]>(
            $"/api/v1.0/blogsite/blogs/info/{Uri.EscapeDataString(category)}");
        Assert.That(categoryResults, Has.Length.EqualTo(1));
        Assert.That(categoryResults![0].AuthorName, Is.EqualTo("writer"));

        var rangeResults = await _client.GetFromJsonAsync<BlogResponse[]>(
            $"/api/v1.0/blogsite/blogs/get/{Uri.EscapeDataString(category)}/2026-01-01T00%3A00%3A00Z/2027-01-01T00%3A00%3A00Z");
        Assert.That(rangeResults, Has.Length.EqualTo(1));

        var forbiddenUpdate = await _client.PutAsJsonAsync(
            $"/api/v1.0/blogsite/user/blogs/update/{created.Id}",
            new { title, category, article });
        Assert.That(forbiddenUpdate.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", writerToken);
        var updatedTitle = "An updated guide to secure software design";
        var updatedResponse = await _client.PutAsJsonAsync(
            $"/api/v1.0/blogsite/user/blogs/update/{created.Id}",
            new { title = updatedTitle, category, article });
        Assert.That(updatedResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var updated = await updatedResponse.Content.ReadFromJsonAsync<BlogResponse>();
        Assert.That(updated!.Title, Is.EqualTo(updatedTitle));

        var deleted = await _client.DeleteAsync(
            $"/api/v1.0/blogsite/user/delete/{Uri.EscapeDataString(updatedTitle)}");
        Assert.That(deleted.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var afterDelete = await _client.GetFromJsonAsync<BlogResponse[]>("/api/v1.0/blogsite/user/getall");
        Assert.That(afterDelete, Is.Empty);

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BlogSiteDbContext>();
        var events = await dbContext.BlogChangeEvents.OrderBy(item => item.Id).ToArrayAsync();
        Assert.That(events.Select(item => item.EventType), Is.EqualTo(new[] { "BlogCreated", "BlogUpdated", "BlogDeleted" }));
        Assert.That(events.All(item => item.ActorUserId.Length > 0), Is.True);
    }

    [Test]
    public async Task Search_RequiresCategoryAndValidDateRanges()
    {
        var noCategory = await _client.GetAsync("/api/v1.0/blogsite/blogs");
        Assert.That(noCategory.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        var reversedRange = await _client.GetAsync(
            "/api/v1.0/blogsite/blogs?category=Development&from=2026-07-01T00%3A00%3A00Z&to=2026-06-01T00%3A00%3A00Z");
        Assert.That(reversedRange.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        var malformedRange = await _client.GetAsync(
            "/api/v1.0/blogsite/blogs/get/Development/not-a-date/also-not-a-date");
        Assert.That(malformedRange.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task BlogMutations_RejectUnauthenticatedInvalidAndMissingResources()
    {
        var unauthenticatedList = await _client.GetAsync("/api/v1.0/blogsite/user/getall");
        Assert.That(unauthenticatedList.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        var unauthenticatedDelete = await _client.DeleteAsync("/api/v1.0/blogsite/user/delete/missing");
        Assert.That(unauthenticatedDelete.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        await RegisterAsync("writer", "writer@example.com", "Writer123");
        var token = await LoginAsync("writer@example.com", "Writer123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var invalidUpdate = await _client.PutAsJsonAsync(
            "/api/v1.0/blogsite/user/blogs/update/123",
            new { title = "short", category = "short", article = "few words" });
        Assert.That(invalidUpdate.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        var missingUpdate = await _client.PutAsJsonAsync(
            "/api/v1.0/blogsite/user/blogs/update/123",
            new
            {
                title = "A thoughtful guide to secure software design",
                category = "Development and Architecture",
                article = string.Join(' ', Enumerable.Repeat("article", 1_000))
            });
        Assert.That(missingUpdate.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        var missingDelete = await _client.DeleteAsync("/api/v1.0/blogsite/user/delete/missing");
        Assert.That(missingDelete.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        var duplicateRegistration = await _client.PostAsJsonAsync(
            "/api/v1.0/blogsite/user/register",
            new { userName = "writer", email = "writer@example.com", password = "Writer123" });
        Assert.That(duplicateRegistration.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task ServiceRoles_ExposeOnlyTheirBoundedEndpoints()
    {
        using var authFactory = new TestApiFactory("Auth");
        using var authClient = authFactory.CreateClient();
        var authServiceBlogRoute = await authClient.GetAsync("/api/v1.0/blogsite/blogs?category=Development");
        Assert.That(authServiceBlogRoute.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        using var blogsFactory = new TestApiFactory("Blogs");
        using var blogsClient = blogsFactory.CreateClient();
        var blogsServiceAuthRoute = await blogsClient.PostAsJsonAsync(
            "/api/v1.0/blogsite/user/login",
            new { email = "reader@example.com", password = "Reader123" });
        Assert.That(blogsServiceAuthRoute.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        var blogsServiceSearchRoute = await blogsClient.GetAsync("/api/v1.0/blogsite/blogs");
        Assert.That(blogsServiceSearchRoute.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    private async Task RegisterAsync(string userName, string email, string password)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1.0/blogsite/user/register",
            new { userName, email, password });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1.0/blogsite/user/login",
            new { email, password });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return login!.AccessToken;
    }

    private sealed record LoginResponse(string AccessToken);

    private sealed record BlogResponse(
        int Id,
        string Title,
        string Category,
        string Article,
        string AuthorName,
        DateTimeOffset CreatedAt);

    private sealed class TestApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = $"BlogSiteTests_{Guid.NewGuid():N}";

        public TestApiFactory(string serviceRole = "All")
        {
            Environment.SetEnvironmentVariable("ServiceRole", serviceRole);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<BlogSiteDbContext>();
                services.RemoveAll<DbContextOptions<BlogSiteDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<BlogSiteDbContext>>();
                services.AddDbContext<BlogSiteDbContext>(options => options
                    .UseInMemoryDatabase(_databaseName)
                    .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
            });
        }
    }
}
