namespace BlogSite.API.Features.Blogs.Contracts;

public sealed record CreateBlogRequest(string? Category, string? Article);

public sealed record BlogSearchResponse(
    int Id,
    string Title,
    string Category,
    string Article,
    string AuthorName,
    DateTimeOffset CreatedAt);

public sealed record UpdateBlogRequest(string? Title, string? Category, string? Article);

public sealed record BlogEventPayload(
    string Title,
    string Category,
    string Article,
    string AuthorName,
    string? AuthorUserId,
    DateTimeOffset CreatedAt);
