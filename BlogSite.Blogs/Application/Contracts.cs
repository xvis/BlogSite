namespace BlogSite.Blogs.Application;

public sealed record CreateBlogRequest(string? Category, string? Article);
public sealed record UpdateBlogRequest(string? Title, string? Category, string? Article);
public sealed record BlogResponse(int Id, string Title, string Category, string Article, string AuthorName, DateTimeOffset CreatedAt);
public sealed record CreateBlogCommand(string Title, string Category, string Article, string UserId, string UserName);
public sealed record UpdateBlogCommand(int Id, string Title, string Category, string Article, string UserId);
public sealed record DeleteBlogCommand(string Title, string UserId);
public sealed record SearchBlogsQuery(string Category, DateTimeOffset? From, DateTimeOffset? To, string? CurrentUserId);
