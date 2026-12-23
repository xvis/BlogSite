namespace BlogSite.API.Domain.Blogs;

public sealed class Blog
{
    public int Id { get; set; }

    public required string Title { get; set; }

    public required string Category { get; set; }

    public required string Article { get; set; }

    public required string AuthorName { get; set; }

    public string? AuthorUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
