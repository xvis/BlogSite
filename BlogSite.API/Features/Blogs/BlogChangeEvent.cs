namespace BlogSite.API.Features.Blogs;

/// <summary>
/// Immutable audit/event-store entry used to record blog commands.
/// Payloads contain a snapshot so projections can be rebuilt from the event stream.
/// </summary>
public sealed class BlogChangeEvent
{
    public long Id { get; set; }

    public int BlogId { get; set; }

    public required string EventType { get; set; }

    public required string Payload { get; set; }

    public required string ActorUserId { get; set; }

    public DateTimeOffset OccurredAt { get; set; }
}
