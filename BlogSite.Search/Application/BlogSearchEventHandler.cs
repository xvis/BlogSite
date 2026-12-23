using System.Text.Json;
using BlogSite.Search.Domain;
using Microsoft.EntityFrameworkCore;

namespace BlogSite.Search.Application;

public sealed class BlogSearchEventProcessor(SearchDbContext dbContext)
{
    public async Task<bool> ApplyAsync(BlogIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        if (integrationEvent.EventId <= 0 || integrationEvent.BlogId <= 0 ||
            integrationEvent.EventType is not ("BlogCreated" or "BlogUpdated" or "BlogDeleted"))
            return false;

        BlogEventPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<BlogEventPayload>(integrationEvent.Payload);
        }
        catch (JsonException)
        {
            return false;
        }

        if (payload is null || string.IsNullOrWhiteSpace(payload.Title) ||
            string.IsNullOrWhiteSpace(payload.Category) || string.IsNullOrWhiteSpace(payload.AuthorName))
            return false;

        var document = await dbContext.BlogDocuments.SingleOrDefaultAsync(
            item => item.BlogId == integrationEvent.BlogId, cancellationToken);
        if (document is not null && document.LastEventId >= integrationEvent.EventId)
            return true;

        document ??= new BlogSearchDocument
        {
            BlogId = integrationEvent.BlogId,
            Title = payload.Title,
            Category = payload.Category,
            Article = payload.Article,
            AuthorName = payload.AuthorName,
            AuthorUserId = payload.AuthorUserId,
            CreatedAt = payload.CreatedAt
        };
        document.Title = payload.Title;
        document.Category = payload.Category;
        document.Article = payload.Article;
        document.AuthorName = payload.AuthorName;
        document.AuthorUserId = payload.AuthorUserId;
        document.CreatedAt = payload.CreatedAt;
        document.LastEventId = integrationEvent.EventId;
        document.IsDeleted = integrationEvent.EventType == "BlogDeleted";

        if (dbContext.Entry(document).State == EntityState.Detached)
            dbContext.BlogDocuments.Add(document);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
