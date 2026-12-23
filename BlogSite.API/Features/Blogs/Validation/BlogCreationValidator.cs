using BlogSite.API.Features.Blogs.Contracts;

namespace BlogSite.API.Features.Blogs.Validation;

public static class BlogCreationValidator
{
    public static Dictionary<string, string[]> Validate(string? title, CreateBlogRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length is < 20 or > 200)
        {
            errors["blogName"] = ["Blog name must be between 20 and 200 characters."];
        }

        if (string.IsNullOrWhiteSpace(request.Category)
            || request.Category.Trim().Length is < 20 or > 100)
        {
            errors[nameof(request.Category)] = ["Category must be between 20 and 100 characters."];
        }

        var wordCount = string.IsNullOrWhiteSpace(request.Article)
            ? 0
            : request.Article.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        if (wordCount < 1_000)
        {
            errors[nameof(request.Article)] = ["Article must contain at least 1000 words."];
        }

        return errors;
    }
}
