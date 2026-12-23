namespace BlogSite.Search.Domain;

public sealed class BlogSearchDocument
{
    public int BlogId { get; set; }
    public required string Title { get; set; }
    public required string Category { get; set; }
    public required string Article { get; set; }
    public required string AuthorName { get; set; }
    public string? AuthorUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public long LastEventId { get; set; }
    public bool IsDeleted { get; set; }
}
