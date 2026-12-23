using BlogSite.Search.Domain;
using Microsoft.EntityFrameworkCore;

namespace BlogSite.Search.Application;

public sealed class BlogSearchQueryHandler(SearchDbContext dbContext)
{
    public async Task<IReadOnlyList<BlogSearchResponse>> SearchAsync(string category, DateTimeOffset? from, DateTimeOffset? to, string? currentUserId, CancellationToken cancellationToken)
    {
        var blogs = dbContext.BlogDocuments.AsNoTracking()
            .Where(blog => !blog.IsDeleted && blog.Category == category.Trim());
        if (!string.IsNullOrWhiteSpace(currentUserId))
            blogs = blogs.Where(blog => blog.AuthorUserId != currentUserId);
        if (from.HasValue) blogs = blogs.Where(blog => blog.CreatedAt >= from.Value);
        if (to.HasValue) blogs = blogs.Where(blog => blog.CreatedAt <= to.Value);

        var results = await blogs.OrderByDescending(blog => blog.CreatedAt).ToListAsync(cancellationToken);
        return results.Select(blog => new BlogSearchResponse(blog.BlogId, blog.Title, blog.Category, blog.Article, blog.AuthorName, blog.CreatedAt)).ToArray();
    }
}
