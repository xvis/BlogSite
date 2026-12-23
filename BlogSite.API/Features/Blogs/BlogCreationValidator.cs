namespace BlogSite.API.Features.Blogs;

public sealed record CreateBlogRequest(string? Category, string? Article);

public static class BlogCreationValidator
{
    public static Dictionary<string, string[]> Validate(string? title, CreateBlogRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length < 20 || title.Trim().Length > 200)
        {
            errors["blogName"] = ["Blog name must be between 20 and 200 characters."];
        }

        if (string.IsNullOrWhiteSpace(request.Category)
            || request.Category.Trim().Length < 20
            || request.Category.Trim().Length > 100)
        {
            errors[nameof(request.Category)] = ["Category must be between 20 and 100 characters."];
        }

        var wordCount = string.IsNullOrWhiteSpace(request.Article)
            ? 0
            : request.Article.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        if (wordCount < 1000)
        {
            errors[nameof(request.Article)] = ["Article must contain at least 1000 words."];
        }

        return errors;
    }
}
