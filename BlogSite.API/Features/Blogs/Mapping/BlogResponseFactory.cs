using BlogSite.API.Domain.Blogs;
using BlogSite.API.Features.Blogs.Contracts;

namespace BlogSite.API.Features.Blogs.Mapping;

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
