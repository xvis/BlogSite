using Microsoft.EntityFrameworkCore;

namespace BlogSite.Blogs.Application;

public sealed class BlogQueryHandler(BlogsDbContext dbContext)
{
    public async Task<IReadOnlyList<BlogResponse>> SearchAsync(SearchBlogsQuery query, CancellationToken cancellationToken)
    {
        var blogs = dbContext.Blogs.AsNoTracking().Where(blog => blog.Category == query.Category.Trim());
        if (!string.IsNullOrWhiteSpace(query.CurrentUserId))
            blogs = blogs.Where(blog => blog.AuthorUserId != query.CurrentUserId);
        if (query.From.HasValue) blogs = blogs.Where(blog => blog.CreatedAt >= query.From.Value);
        if (query.To.HasValue) blogs = blogs.Where(blog => blog.CreatedAt <= query.To.Value);

        var results = await blogs.OrderByDescending(blog => blog.CreatedAt).ToListAsync(cancellationToken);
        return results.Select(blog => new BlogResponse(blog.Id, blog.Title, blog.Category, blog.Article, blog.AuthorName, blog.CreatedAt)).ToArray();
    }

    public async Task<IReadOnlyList<BlogResponse>> GetMyBlogsAsync(string userId, CancellationToken cancellationToken)
    {
        var blogs = await dbContext.Blogs.AsNoTracking()
            .Where(blog => blog.AuthorUserId == userId)
            .OrderByDescending(blog => blog.CreatedAt)
            .ToListAsync(cancellationToken);
        return blogs.Select(blog => new BlogResponse(blog.Id, blog.Title, blog.Category, blog.Article, blog.AuthorName, blog.CreatedAt)).ToArray();
    }
}
