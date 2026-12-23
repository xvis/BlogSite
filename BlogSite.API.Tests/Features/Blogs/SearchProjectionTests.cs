using System.Net.Http.Json;
using BlogSite.Search;
using BlogSite.Search.Application;
using BlogSite.Search.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;

namespace BlogSite.API.Tests.Features.Blogs;

[TestFixture]
[NonParallelizable]
public sealed class SearchProjectionTests
{
    private readonly Dictionary<string, string?> _originalEnvironment = new();

    [SetUp]
    public void SaveEnvironment()
    {
        foreach (var name in new[]
        {
            "ASPNETCORE_ENVIRONMENT", "ConnectionStrings__Search", "Jwt__Key", "Jwt__Issuer",
            "Jwt__Audience", "Integration__EventKey"
        })
        {
            _originalEnvironment[name] = Environment.GetEnvironmentVariable(name);
        }
    }

    [TearDown]
    public void RestoreEnvironment()
    {
        foreach (var (name, value) in _originalEnvironment)
            Environment.SetEnvironmentVariable(name, value);
    }

    [Test]
    public async Task EventProjection_IsIdempotentAndDoesNotResurrectDeletedBlogs()
    {
        var options = new DbContextOptionsBuilder<SearchDbContext>()
            .UseInMemoryDatabase($"SearchProjection_{Guid.NewGuid():N}")
            .Options;
        await using var db = new SearchDbContext(options);
        var processor = new BlogSearchEventProcessor(db);
        var queries = new BlogSearchQueryHandler(db);
        const string payload = "{\"Title\":\"A sufficiently long searchable blog title\",\"Category\":\"Development and Architecture\",\"Article\":\"article content\",\"AuthorName\":\"writer\",\"AuthorUserId\":\"writer-id\",\"CreatedAt\":\"2026-12-23T12:00:00+00:00\"}";

        var created = new BlogIntegrationEvent(1, 42, "BlogCreated", payload, DateTimeOffset.UtcNow);
        Assert.That(await processor.ApplyAsync(created, CancellationToken.None), Is.True);
        Assert.That(await processor.ApplyAsync(created, CancellationToken.None), Is.True);
        Assert.That(await queries.SearchAsync("Development and Architecture", null, null, "reader-id", CancellationToken.None), Has.Length.EqualTo(1));
        Assert.That(await queries.SearchAsync("Development and Architecture", null, null, "writer-id", CancellationToken.None), Is.Empty);

        var deleted = created with { EventId = 3, EventType = "BlogDeleted" };
        Assert.That(await processor.ApplyAsync(deleted, CancellationToken.None), Is.True);
        Assert.That(await processor.ApplyAsync(created with { EventId = 2, EventType = "BlogUpdated" }, CancellationToken.None), Is.True);
        Assert.That(await queries.SearchAsync("Development and Architecture", null, null, "reader-id", CancellationToken.None), Is.Empty);
    }

    [Test]
    public async Task SearchHttpEndpoint_RequiresPrivateKeyForEventIngestion()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("ConnectionStrings__Search", "Server=localhost;Database=unused");
        Environment.SetEnvironmentVariable("Jwt__Key", "SearchEndpointSigningKeyAtLeast32Bytes_Long");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "BlogSite.Tests");
        Environment.SetEnvironmentVariable("Jwt__Audience", "BlogSite.Tests");
        Environment.SetEnvironmentVariable("Integration__EventKey", "SearchEndpointEventKeyAtLeast32Bytes_Long");

        using var factory = new SearchTestFactory();
        using var client = factory.CreateClient();
        var body = new BlogIntegrationEvent(1, 42, "BlogCreated", "{}", DateTimeOffset.UtcNow);
        using var response = await client.PostAsJsonAsync("/internal/events", body);

        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task SearchHttpRoutesIngestEventsAndValidateCategoryAndDateFilters()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("ConnectionStrings__Search", "Server=localhost;Database=unused");
        Environment.SetEnvironmentVariable("Jwt__Key", "SearchEndpointSigningKeyAtLeast32Bytes_Long");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "BlogSite.Tests");
        Environment.SetEnvironmentVariable("Jwt__Audience", "BlogSite.Tests");
        Environment.SetEnvironmentVariable("Integration__EventKey", "SearchEndpointEventKeyAtLeast32Bytes_Long");

        using var factory = new SearchTestFactory();
        using var client = factory.CreateClient();
        const string category = "Development and Architecture";
        const string payload = "{\"Title\":\"A sufficiently long searchable blog title\",\"Category\":\"Development and Architecture\",\"Article\":\"article content\",\"AuthorName\":\"writer\",\"AuthorUserId\":\"writer-id\",\"CreatedAt\":\"2026-12-23T12:00:00+00:00\"}";
        using var request = new HttpRequestMessage(HttpMethod.Post, "/internal/events")
        {
            Content = JsonContent.Create(new BlogIntegrationEvent(1, 42, "BlogCreated", payload, DateTimeOffset.UtcNow))
        };
        request.Headers.Add("X-Blog-Event-Key", "SearchEndpointEventKeyAtLeast32Bytes_Long");
        using var accepted = await client.SendAsync(request);
        Assert.That(accepted.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));

        var categorySearch = await client.GetAsync($"/api/v1.0/blogsite/blogs?category={Uri.EscapeDataString(category)}");
        Assert.That(categorySearch.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
        var missingCategory = await client.GetAsync("/api/v1.0/blogsite/blogs");
        Assert.That(missingCategory.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.BadRequest));
        var invalidRange = await client.GetAsync($"/api/v1.0/blogsite/blogs?category={Uri.EscapeDataString(category)}&from=2026-12-24&to=2026-12-22");
        Assert.That(invalidRange.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.BadRequest));
        var invalidDate = await client.GetAsync($"/api/v1.0/blogsite/blogs/get/{Uri.EscapeDataString(category)}/not-a-date/also-not-a-date");
        Assert.That(invalidDate.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.BadRequest));
        var dateSearch = await client.GetAsync($"/api/v1.0/blogsite/blogs/get/{Uri.EscapeDataString(category)}/2026-12-22/2026-12-24");
        Assert.That(dateSearch.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
    }

    private sealed class SearchTestFactory : WebApplicationFactory<SearchWebHost>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            var databaseName = $"SearchEndpoint_{Guid.NewGuid():N}";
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
