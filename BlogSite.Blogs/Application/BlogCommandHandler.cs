using System.Text.Json;
using BlogSite.Blogs.Domain;
using Microsoft.EntityFrameworkCore;

namespace BlogSite.Blogs.Application;

public sealed class BlogCommandHandler(BlogsDbContext dbContext)
{
    public async Task<(BlogResponse? Response, string Error)> CreateAsync(CreateBlogCommand command, CancellationToken cancellationToken)
    {
        var errors = BlogCreationValidator.Validate(command.Title, new CreateBlogRequest(command.Category, command.Article));
        if (errors.Count > 0) return (null, "VALIDATION");

        var blog = new Blog
        {
            Title = command.Title.Trim(), Category = command.Category.Trim(), Article = command.Article.Trim(),
            AuthorName = command.UserName, AuthorUserId = command.UserId, CreatedAt = DateTimeOffset.UtcNow
        };

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        dbContext.Blogs.Add(blog);
        await dbContext.SaveChangesAsync(cancellationToken);
        dbContext.BlogChangeEvents.Add(CreateEvent(blog, "BlogCreated", command.UserId));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (Map(blog), string.Empty);
    }

    public async Task<(BlogResponse? Response, string Error)> UpdateAsync(UpdateBlogCommand command, CancellationToken cancellationToken)
    {
        var blog = await dbContext.Blogs.FirstOrDefaultAsync(item => item.Id == command.Id && item.AuthorUserId == command.UserId, cancellationToken);
        if (blog is null) return (null, "NOT_FOUND");

        var errors = BlogCreationValidator.Validate(command.Title, new CreateBlogRequest(command.Category, command.Article));
        if (errors.Count > 0) return (null, "VALIDATION");

        blog.Title = command.Title.Trim(); blog.Category = command.Category.Trim(); blog.Article = command.Article.Trim();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        dbContext.BlogChangeEvents.Add(CreateEvent(blog, "BlogUpdated", command.UserId));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (Map(blog), string.Empty);
    }

    public async Task<(bool Deleted, string Error)> DeleteAsync(DeleteBlogCommand command, CancellationToken cancellationToken)
    {
        var blog = await dbContext.Blogs.FirstOrDefaultAsync(item => item.AuthorUserId == command.UserId && item.Title == command.Title, cancellationToken);
        if (blog is null) return (false, "NOT_FOUND");

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        dbContext.BlogChangeEvents.Add(CreateEvent(blog, "BlogDeleted", command.UserId));
        dbContext.Blogs.Remove(blog);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (true, string.Empty);
    }

    private static BlogChangeEvent CreateEvent(Blog blog, string eventType, string actorUserId) => new()
    {
        BlogId = blog.Id,
        EventType = eventType,
        Payload = JsonSerializer.Serialize(new BlogEventPayload(blog.Title, blog.Category, blog.Article, blog.AuthorName, blog.AuthorUserId, blog.CreatedAt)),
        ActorUserId = actorUserId,
        OccurredAt = DateTimeOffset.UtcNow
    };

    private static BlogResponse Map(Blog blog) => new(blog.Id, blog.Title, blog.Category, blog.Article, blog.AuthorName, blog.CreatedAt);
}

public sealed record BlogEventPayload(string Title, string Category, string Article, string AuthorName, string? AuthorUserId, DateTimeOffset CreatedAt);
