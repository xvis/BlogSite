using System.Net;
using BlogSite.Blogs;
using BlogSite.Blogs.Domain;
using BlogSite.Blogs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace BlogSite.API.Tests.Features.Blogs;

[TestFixture]
[NonParallelizable]
public sealed class BlogSearchOutboxPublisherTests
{
    [Test]
    public async Task PublisherMarksEventDeliveredAfterSearchAcceptsIt()
    {
        var databaseName = $"OutboxPublisher_{Guid.NewGuid():N}";
        var services = new ServiceCollection();
        services.AddDbContext<BlogsDbContext>(options => options.UseInMemoryDatabase(databaseName));
        await using var provider = services.BuildServiceProvider();
        await SeedEventAsync(provider);

        var handler = new RecordingHandler(HttpStatusCode.OK);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://search-service/") };
        var httpClientFactory = new StubHttpClientFactory(client);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["SearchService:BaseAddress"] = "http://search-service/",
            ["Integration:EventKey"] = "OutboxPublisherEventKeyAtLeast32Bytes_Long"
        }).Build();
        using var publisher = new BlogSearchOutboxPublisher(
            provider.GetRequiredService<IServiceScopeFactory>(), httpClientFactory, configuration,
            NullLogger<BlogSearchOutboxPublisher>.Instance);

        await publisher.StartAsync(CancellationToken.None);
        var deadline = DateTime.UtcNow.AddSeconds(3);
        while (DateTime.UtcNow < deadline)
        {
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BlogsDbContext>();
            if (await db.BlogChangeEvents.AnyAsync(item => item.PublishedAt != null))
                break;
            await Task.Delay(20);
        }
        await publisher.StopAsync(CancellationToken.None);

        await using var verifyScope = provider.CreateAsyncScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<BlogsDbContext>();
        var publishedEvent = await verifyDb.BlogChangeEvents.SingleAsync();
        Assert.That(publishedEvent.PublishedAt, Is.Not.Null);
        Assert.That(handler.RequestCount, Is.EqualTo(1));
        Assert.That(handler.EventKey, Is.EqualTo("OutboxPublisherEventKeyAtLeast32Bytes_Long"));
    }

    [Test]
    public async Task PublisherLeavesRejectedEventPendingAndStopsWhenSearchIsNotConfigured()
    {
        var databaseName = $"OutboxRetry_{Guid.NewGuid():N}";
        var services = new ServiceCollection();
        services.AddDbContext<BlogsDbContext>(options => options.UseInMemoryDatabase(databaseName));
        await using var provider = services.BuildServiceProvider();
        await SeedEventAsync(provider);

        var handler = new RecordingHandler(HttpStatusCode.ServiceUnavailable);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://search-service/") };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["SearchService:BaseAddress"] = "http://search-service/",
            ["Integration:EventKey"] = "OutboxPublisherEventKeyAtLeast32Bytes_Long"
        }).Build();
        using var publisher = new BlogSearchOutboxPublisher(
            provider.GetRequiredService<IServiceScopeFactory>(), new StubHttpClientFactory(client), configuration,
            NullLogger<BlogSearchOutboxPublisher>.Instance);

        await publisher.StartAsync(CancellationToken.None);
        await Task.Delay(100);
        await publisher.StopAsync(CancellationToken.None);

        await using var verifyScope = provider.CreateAsyncScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<BlogsDbContext>();
        Assert.That(await verifyDb.BlogChangeEvents.AnyAsync(item => item.PublishedAt != null), Is.False);
        Assert.That(handler.RequestCount, Is.GreaterThanOrEqualTo(1));

        var disabledPublisher = new BlogSearchOutboxPublisher(
            provider.GetRequiredService<IServiceScopeFactory>(), new StubHttpClientFactory(client),
            new ConfigurationBuilder().Build(), NullLogger<BlogSearchOutboxPublisher>.Instance);
        await disabledPublisher.StartAsync(CancellationToken.None);
        await disabledPublisher.StopAsync(CancellationToken.None);
        disabledPublisher.Dispose();
    }

    private static async Task SeedEventAsync(IServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BlogsDbContext>();
        db.BlogChangeEvents.Add(new BlogChangeEvent
        {
            BlogId = 10,
            EventType = "BlogCreated",
            Payload = "{\"Title\":\"A blog title\"}",
            ActorUserId = "writer-id",
            OccurredAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private sealed class StubHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class RecordingHandler(HttpStatusCode responseStatus) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }
        public string? EventKey { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            EventKey = request.Headers.GetValues("X-Blog-Event-Key").Single();
            return Task.FromResult(new HttpResponseMessage(responseStatus));
        }
    }
}
