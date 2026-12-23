using Microsoft.EntityFrameworkCore;

namespace BlogSite.Blogs.Application;

public sealed class BlogQueryHandler(BlogsDbContext dbContext)
{
    public async Task<IReadOnlyList<BlogResponse>> GetMyBlogsAsync(string userId, CancellationToken cancellationToken)
    {
        var blogs = await dbContext.Blogs.AsNoTracking()
            .Where(blog => blog.AuthorUserId == userId)
            .OrderByDescending(blog => blog.CreatedAt)
            .ToListAsync(cancellationToken);
        return blogs.Select(blog => new BlogResponse(blog.Id, blog.Title, blog.Category, blog.Article, blog.AuthorName, blog.CreatedAt)).ToArray();
    }
}
