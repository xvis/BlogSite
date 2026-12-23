namespace BlogSite.Search.Domain;

public sealed record BlogIntegrationEvent(long EventId, int BlogId, string EventType, string Payload, DateTimeOffset OccurredAt);
public sealed record BlogEventPayload(string Title, string Category, string Article, string AuthorName, string? AuthorUserId, DateTimeOffset CreatedAt);
public sealed record BlogSearchResponse(int Id, string Title, string Category, string Article, string AuthorName, DateTimeOffset CreatedAt);
