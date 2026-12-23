namespace BlogSite.Blogs.Domain;

public sealed class BlogChangeEvent
{
    public long Id { get; set; }
    public int BlogId { get; set; }
    public required string EventType { get; set; }
    public required string Payload { get; set; }
    public required string ActorUserId { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
}
