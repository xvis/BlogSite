using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BlogSite.Search.Application;
using BlogSite.Search.Domain;

namespace BlogSite.Search;

public static class SearchEndpoints
{
    public static IEndpointRouteBuilder MapSearchEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1.0/blogsite/blogs", SearchBlogs)
            .WithName("SearchBlogs").WithTags("Blog Search")
            .Produces<IReadOnlyList<BlogSearchResponse>>().ProducesValidationProblem();
        endpoints.MapGet("/api/v1.0/blogsite/blogs/info/{category}",
                (string category, ClaimsPrincipal principal, BlogSearchQueryHandler query, CancellationToken cancellationToken) =>
                    SearchBlogs(category, null, null, principal, query, cancellationToken))
            .WithName("SearchCategoryBlogs").WithTags("Blog Search");
        endpoints.MapGet("/api/v1.0/blogsite/blogs/get/{category}/{durationFromRange}/{durationToRange}", SearchBlogsByDateRange)
            .WithName("SearchBlogsByDateRange").WithTags("Blog Search").ProducesValidationProblem();
        endpoints.MapPost("/internal/events", ApplyEvent).WithName("ApplyBlogEvent").WithTags("Internal").ExcludeFromDescription();
        return endpoints;
    }

    private static async Task<IResult> SearchBlogs(string? category, DateTimeOffset? from, DateTimeOffset? to,
        ClaimsPrincipal principal, BlogSearchQueryHandler query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(category))
            return Results.ValidationProblem(new Dictionary<string, string[]> { [nameof(category)] = ["A category is required."] });
        if (from.HasValue && to.HasValue && from > to)
            return Results.ValidationProblem(new Dictionary<string, string[]> { [nameof(from)] = ["The 'from' date must be earlier than or equal to the 'to' date."] });

        var currentUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Results.Ok(await query.SearchAsync(category, from, to, currentUserId, cancellationToken));
    }

    private static async Task<IResult> SearchBlogsByDateRange(string category, string durationFromRange,
        string durationToRange, ClaimsPrincipal principal, BlogSearchQueryHandler query, CancellationToken cancellationToken)
    {
        if (!DateTimeOffset.TryParse(durationFromRange, out var from) || !DateTimeOffset.TryParse(durationToRange, out var to))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["duration"] = ["Both date range values must be valid dates."] });
        return await SearchBlogs(category, from, to, principal, query, cancellationToken);
    }

    private static async Task<IResult> ApplyEvent(BlogIntegrationEvent integrationEvent, HttpRequest request,
        BlogSearchEventProcessor handler, IConfiguration configuration, CancellationToken cancellationToken)
    {
        var expectedKey = configuration["Integration:EventKey"];
        var suppliedKey = request.Headers["X-Blog-Event-Key"].ToString();
        if (string.IsNullOrEmpty(expectedKey) || !FixedTimeEquals(expectedKey, suppliedKey))
            return Results.Unauthorized();

        return await handler.ApplyAsync(integrationEvent, cancellationToken)
            ? Results.Ok()
            : Results.BadRequest(new { error = "The blog event is invalid." });
    }

    private static bool FixedTimeEquals(string expected, string supplied)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
        return expectedBytes.Length == suppliedBytes.Length && CryptographicOperations.FixedTimeEquals(expectedBytes, suppliedBytes);
    }
}
