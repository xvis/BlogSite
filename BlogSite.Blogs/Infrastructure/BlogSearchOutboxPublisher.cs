using System.Net.Http.Json;
using BlogSite.Blogs.Domain;
using Microsoft.EntityFrameworkCore;

namespace BlogSite.Blogs.Infrastructure;

public sealed class BlogSearchOutboxPublisher(
    IServiceScopeFactory scopeFactory,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<BlogSearchOutboxPublisher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var baseAddress = configuration["SearchService:BaseAddress"];
        var eventKey = configuration["Integration:EventKey"];
        if (!Uri.TryCreate(baseAddress, UriKind.Absolute, out _) || string.IsNullOrWhiteSpace(eventKey))
        {
            BlogSearchOutboxLog.PublisherDisabled(logger);
            return;
        }

        var client = httpClientFactory.CreateClient("SearchService");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var sentAny = await PublishBatchAsync(client, eventKey, stoppingToken);
                if (!sentAny)
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                BlogSearchOutboxLog.PublishFailed(logger, exception);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task<bool> PublishBatchAsync(HttpClient client, string eventKey, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BlogsDbContext>();
        var events = await dbContext.BlogChangeEvents
            .Where(item => item.PublishedAt == null)
            .OrderBy(item => item.Id)
            .Take(50)
            .ToListAsync(cancellationToken);
        if (events.Count == 0)
            return false;

        foreach (var blogEvent in events)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "internal/events")
            {
                Content = JsonContent.Create(new SearchIntegrationEvent(blogEvent.Id, blogEvent.BlogId,
                    blogEvent.EventType, blogEvent.Payload, blogEvent.OccurredAt))
            };
            request.Headers.Add("X-Blog-Event-Key", eventKey);
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                BlogSearchOutboxLog.EventRejected(logger, (int)response.StatusCode, blogEvent.Id);
                return false;
            }
            blogEvent.PublishedAt = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private sealed record SearchIntegrationEvent(long EventId, int BlogId, string EventType, string Payload, DateTimeOffset OccurredAt);
}

internal static partial class BlogSearchOutboxLog
{
    [LoggerMessage(LogLevel.Warning, "Search outbox publisher is disabled because SearchService:BaseAddress or Integration:EventKey is missing.")]
    public static partial void PublisherDisabled(ILogger logger);

    [LoggerMessage(LogLevel.Error, "Failed to publish blog search outbox events; the events will be retried.")]
    public static partial void PublishFailed(ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Warning, "Search service returned {StatusCode} for blog event {EventId}; event remains in the outbox.")]
    public static partial void EventRejected(ILogger logger, int statusCode, long eventId);
}
