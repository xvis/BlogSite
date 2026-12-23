using BlogSite.API.Data;
using BlogSite.API.Domain.Blogs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace BlogSite.API.Features.Blogs;

public static class BlogEndpoints
{
    public static IEndpointRouteBuilder MapBlogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1.0/blogsite/blogs", SearchBlogs)
            .WithName("SearchBlogs")
            .WithTags("Blogs")
            .WithSummary("Search blogs by category and optional creation date range.")
            .Produces<IReadOnlyList<BlogSearchResponse>>()
            .ProducesValidationProblem();

        endpoints.MapGet("/api/v1.0/blogsite/blogs/info/{category}", SearchCategoryBlogs)
            .WithName("SearchCategoryBlogs")
            .WithTags("Blogs")
            .WithSummary("Fetch blogs for a category.")
            .Produces<IReadOnlyList<BlogSearchResponse>>();

        endpoints.MapGet("/api/v1.0/blogsite/blogs/get/{category}/{durationFromRange}/{durationToRange}", SearchBlogsByDateRange)
            .WithName("SearchBlogsByDateRange")
            .WithTags("Blogs")
            .WithSummary("Fetch blogs for a category and inclusive date range.")
            .Produces<IReadOnlyList<BlogSearchResponse>>()
            .ProducesValidationProblem();

        endpoints.MapPost("/api/v1.0/blogsite/user/blogs/add/{blogName}", CreateBlog)
            .RequireAuthorization()
            .WithName("CreateBlog")
            .WithTags("Blogs")
            .WithSummary("Create a blog as the authenticated user.")
            .Produces<BlogSearchResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized);

        endpoints.MapPut("/api/v1.0/blogsite/user/blogs/update/{id:int}", UpdateBlog)
            .RequireAuthorization()
            .WithName("UpdateBlog")
            .WithTags("Blogs")
            .WithSummary("Update a blog owned by the authenticated user.")
            .Produces<BlogSearchResponse>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

        endpoints.MapGet("/api/v1.0/blogsite/user/getall", GetMyBlogs)
            .RequireAuthorization()
            .WithName("GetMyBlogs")
            .WithTags("Blogs")
            .WithSummary("Get blogs created by the authenticated user.")
            .Produces<IReadOnlyList<BlogSearchResponse>>()
            .Produces(StatusCodes.Status401Unauthorized);

        endpoints.MapDelete("/api/v1.0/blogsite/user/delete/{blogName}", DeleteMyBlog)
            .RequireAuthorization()
            .WithName("DeleteMyBlog")
            .WithTags("Blogs")
            .WithSummary("Delete a blog owned by the authenticated user.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        return endpoints;
    }

    private static async Task<IResult> GetMyBlogs(
        ClaimsPrincipal principal,
        BlogSiteDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Results.Unauthorized();
        }

        var blogs = await dbContext.Blogs
            .AsNoTracking()
            .Where(blog => blog.AuthorUserId == userId)
            .OrderByDescending(blog => blog.CreatedAt)
            .ToListAsync(cancellationToken);

        return Results.Ok(blogs.Select(BlogResponseFactory.Create).ToArray());
    }

    private static async Task<IResult> DeleteMyBlog(
        string blogName,
        ClaimsPrincipal principal,
        BlogSiteDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Results.Unauthorized();
        }

        var blog = await dbContext.Blogs
            .FirstOrDefaultAsync(
                item => item.AuthorUserId == userId && item.Title == blogName,
                cancellationToken);

        if (blog is null)
        {
            return Results.NotFound();
        }

        var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        dbContext.BlogChangeEvents.Add(CreateEvent(blog, "BlogDeleted", userId));
        dbContext.Blogs.Remove(blog);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> CreateBlog(
        string blogName,
        CreateBlogRequest request,
        ClaimsPrincipal principal,
        BlogSiteDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var errors = BlogCreationValidator.Validate(blogName, request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var userName = principal.Identity?.Name;
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(userName))
        {
            return Results.Unauthorized();
        }

        var blog = new Blog
        {
            Title = blogName.Trim(),
            Category = request.Category!.Trim(),
            Article = request.Article!.Trim(),
            AuthorName = userName,
            AuthorUserId = userId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        dbContext.Blogs.Add(blog);
        await dbContext.SaveChangesAsync(cancellationToken);
        dbContext.BlogChangeEvents.Add(CreateEvent(blog, "BlogCreated", userId));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var response = BlogResponseFactory.Create(blog);
        return Results.Created($"/api/v1.0/blogsite/blogs/{blog.Id}", response);
    }

    private static async Task<IResult> UpdateBlog(
        int id,
        UpdateBlogRequest request,
        ClaimsPrincipal principal,
        BlogSiteDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Results.Unauthorized();
        }

        var createRequest = new CreateBlogRequest(request.Category, request.Article);
        var errors = BlogCreationValidator.Validate(request.Title, createRequest);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var blog = await dbContext.Blogs.FirstOrDefaultAsync(
            item => item.Id == id && item.AuthorUserId == userId,
            cancellationToken);
        if (blog is null)
        {
            return Results.NotFound();
        }

        blog.Title = request.Title!.Trim();
        blog.Category = request.Category!.Trim();
        blog.Article = request.Article!.Trim();
        var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        dbContext.BlogChangeEvents.Add(CreateEvent(blog, "BlogUpdated", userId));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Results.Ok(BlogResponseFactory.Create(blog));
    }

    private static BlogChangeEvent CreateEvent(Blog blog, string eventType, string actorUserId) => new()
    {
        BlogId = blog.Id,
        EventType = eventType,
        Payload = JsonSerializer.Serialize(new BlogEventPayload(
            blog.Title,
            blog.Category,
            blog.Article,
            blog.AuthorName,
            blog.AuthorUserId,
            blog.CreatedAt)),
        ActorUserId = actorUserId,
        OccurredAt = DateTimeOffset.UtcNow
    };

    private static Task<IResult> SearchCategoryBlogs(
        string category,
        ClaimsPrincipal principal,
        BlogSiteDbContext dbContext,
        CancellationToken cancellationToken) =>
        SearchBlogs(category, null, null, principal, dbContext, cancellationToken);

    private static Task<IResult> SearchBlogsByDateRange(
        string category,
        string durationFromRange,
        string durationToRange,
        ClaimsPrincipal principal,
        BlogSiteDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (!DateTimeOffset.TryParse(durationFromRange, out var from)
            || !DateTimeOffset.TryParse(durationToRange, out var to))
        {
            return Task.FromResult(Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["duration"] = ["Both date range values must be valid dates."]
            }));
        }

        return SearchBlogs(category, from, to, principal, dbContext, cancellationToken);
    }

    private static async Task<IResult> SearchBlogs(
        [FromQuery] string? category,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        ClaimsPrincipal principal,
        BlogSiteDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(category)] = ["A category is required."]
            });
        }

        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(from)] = ["The 'from' date must be earlier than or equal to the 'to' date."]
            });
        }

        var normalizedCategory = category.Trim();
        var blogs = dbContext.Blogs
            .AsNoTracking()
            .Where(blog => blog.Category == normalizedCategory);

        var currentUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(currentUserId))
        {
            blogs = blogs.Where(blog => blog.AuthorUserId != currentUserId);
        }

        if (from.HasValue)
        {
            blogs = blogs.Where(blog => blog.CreatedAt >= from.Value);
        }

        if (to.HasValue)
        {
            blogs = blogs.Where(blog => blog.CreatedAt <= to.Value);
        }

        var results = await blogs
            .OrderByDescending(blog => blog.CreatedAt)
            .ToListAsync(cancellationToken);

        return Results.Ok(results.Select(BlogResponseFactory.Create).ToArray());
    }
}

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

public static class BlogResponseFactory
{
    public static BlogSearchResponse Create(Blog blog) => new(
        blog.Id,
        blog.Title,
        blog.Category,
        blog.Article,
        blog.AuthorName,
        blog.CreatedAt);
}
