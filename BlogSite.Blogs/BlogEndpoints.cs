using System.Security.Claims;
using BlogSite.Blogs.Application;

namespace BlogSite.Blogs;

public static class BlogEndpoints
{
    public static IEndpointRouteBuilder MapBlogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1.0/blogsite/blogs", SearchBlogs).WithName("SearchBlogs").WithTags("Blogs").Produces<IReadOnlyList<BlogResponse>>().ProducesValidationProblem();
        endpoints.MapGet("/api/v1.0/blogsite/blogs/info/{category}", (string category, ClaimsPrincipal principal, BlogQueryHandler query, CancellationToken cancellationToken) => SearchBlogs(category, null, null, principal, query, cancellationToken)).WithName("SearchCategoryBlogs").WithTags("Blogs");
        endpoints.MapGet("/api/v1.0/blogsite/blogs/get/{category}/{durationFromRange}/{durationToRange}", SearchBlogsByDateRange).WithName("SearchBlogsByDateRange").WithTags("Blogs").ProducesValidationProblem();
        endpoints.MapPost("/api/v1.0/blogsite/user/blogs/add/{blogName}", CreateBlog).RequireAuthorization().WithName("CreateBlog").WithTags("Blogs").Produces<BlogResponse>(201).ProducesValidationProblem();
        endpoints.MapPut("/api/v1.0/blogsite/user/blogs/update/{id:int}", UpdateBlog).RequireAuthorization().WithName("UpdateBlog").WithTags("Blogs").Produces<BlogResponse>().ProducesValidationProblem().Produces(404);
        endpoints.MapGet("/api/v1.0/blogsite/user/getall", GetMyBlogs).RequireAuthorization().WithName("GetMyBlogs").WithTags("Blogs").Produces<IReadOnlyList<BlogResponse>>();
        endpoints.MapDelete("/api/v1.0/blogsite/user/delete/{blogName}", DeleteBlog).RequireAuthorization().WithName("DeleteMyBlog").WithTags("Blogs").Produces(204).Produces(404);
        return endpoints;
    }

    private static async Task<IResult> CreateBlog(string blogName, CreateBlogRequest request, ClaimsPrincipal principal, BlogCommandHandler commands, CancellationToken cancellationToken)
    {
        var errors = BlogCreationValidator.Validate(blogName, request);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var userName = principal.Identity?.Name;
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(userName)) return Results.Unauthorized();

        var (response, error) = await commands.CreateAsync(new CreateBlogCommand(blogName, request.Category!, request.Article!, userId, userName), cancellationToken);
        return error == "VALIDATION" ? Results.ValidationProblem(errors) : response is null ? Results.BadRequest() : Results.Created($"/api/v1.0/blogsite/blogs/{response.Id}", response);
    }

    private static async Task<IResult> UpdateBlog(int id, UpdateBlogRequest request, ClaimsPrincipal principal, BlogCommandHandler commands, CancellationToken cancellationToken)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Results.Unauthorized();
        var errors = BlogCreationValidator.Validate(request.Title, new CreateBlogRequest(request.Category, request.Article));
        if (errors.Count > 0) return Results.ValidationProblem(errors);

        var (response, error) = await commands.UpdateAsync(new UpdateBlogCommand(id, request.Title!, request.Category!, request.Article!, userId), cancellationToken);
        return error switch { "NOT_FOUND" => Results.NotFound(), "VALIDATION" => Results.ValidationProblem(errors), _ => response is null ? Results.BadRequest() : Results.Ok(response) };
    }

    private static async Task<IResult> DeleteBlog(string blogName, ClaimsPrincipal principal, BlogCommandHandler commands, CancellationToken cancellationToken)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Results.Unauthorized();
        var (deleted, error) = await commands.DeleteAsync(new DeleteBlogCommand(blogName, userId), cancellationToken);
        return error == "NOT_FOUND" ? Results.NotFound() : deleted ? Results.NoContent() : Results.BadRequest();
    }

    private static async Task<IResult> GetMyBlogs(ClaimsPrincipal principal, BlogQueryHandler query, CancellationToken cancellationToken)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Results.Unauthorized();
        return Results.Ok(await query.GetMyBlogsAsync(userId, cancellationToken));
    }

    private static async Task<IResult> SearchBlogs(string? category, DateTimeOffset? from, DateTimeOffset? to, ClaimsPrincipal principal, BlogQueryHandler query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(category)) return Results.ValidationProblem(new Dictionary<string, string[]> { [nameof(category)] = ["A category is required."] });
        if (from.HasValue && to.HasValue && from > to) return Results.ValidationProblem(new Dictionary<string, string[]> { [nameof(from)] = ["The 'from' date must be earlier than or equal to the 'to' date."] });
        var currentUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Results.Ok(await query.SearchAsync(new SearchBlogsQuery(category, from, to, currentUserId), cancellationToken));
    }

    private static async Task<IResult> SearchBlogsByDateRange(string category, string durationFromRange, string durationToRange, ClaimsPrincipal principal, BlogQueryHandler query, CancellationToken cancellationToken)
    {
        if (!DateTimeOffset.TryParse(durationFromRange, out var from) || !DateTimeOffset.TryParse(durationToRange, out var to))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["duration"] = ["Both date range values must be valid dates."] });
        return await SearchBlogs(category, from, to, principal, query, cancellationToken);
    }
}
