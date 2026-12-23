using BlogSite.API.Features.Blogs.Contracts;
using BlogSite.API.Features.Blogs.Validation;
using NUnit.Framework;

namespace BlogSite.API.Tests.Features.Blogs;

[TestFixture]
public sealed class BlogCreationValidatorTests
{
    private static readonly string ValidArticle = string.Join(' ', Enumerable.Repeat("word", 1000));

    [Test]
    public void Validate_ValidBlog_ReturnsNoErrors()
    {
        var errors = BlogCreationValidator.Validate(
            "A sufficiently long blog title",
            new CreateBlogRequest("Development and Architecture", ValidArticle));

        Assert.That(errors, Is.Empty);
    }

    [Test]
    public void Validate_ShortTitleAndCategoryAndArticle_ReturnsAllErrors()
    {
        var errors = BlogCreationValidator.Validate("Short", new CreateBlogRequest("Tech", "only a few words"));

        Assert.That(errors.Keys, Is.EquivalentTo(new[] { "blogName", "Category", "Article" }));
    }

    [Test]
    public void Validate_ArticleCountsWordsAcrossWhitespace()
    {
        var article = string.Join('\n', Enumerable.Repeat("word", 1000));

        var errors = BlogCreationValidator.Validate(
            "A sufficiently long blog title",
            new CreateBlogRequest("Development and Architecture", article));

        Assert.That(errors, Is.Empty);
    }

    [Test]
    public void Validate_TitleOrCategoryExceedingDatabaseLimit_ReturnsFieldErrors()
    {
        var title = new string('t', 201);
        var category = new string('c', 101);

        var errors = BlogCreationValidator.Validate(title, new CreateBlogRequest(category, ValidArticle));

        Assert.That(errors.Keys, Is.EquivalentTo(new[] { "blogName", "Category" }));
    }

    [Test]
    public void Validate_TitleAndCategoryAtMinimumLength_AreAccepted()
    {
        var errors = BlogCreationValidator.Validate(
            new string('t', 20),
            new CreateBlogRequest(new string('c', 20), ValidArticle));

        Assert.That(errors, Is.Empty);
    }

    [Test]
    public void Validate_WhitespaceOnlyRequiredValues_AreRejected()
    {
        var errors = BlogCreationValidator.Validate(
            new string(' ', 30),
            new CreateBlogRequest(new string(' ', 30), new string(' ', 1_000)));

        Assert.That(errors.Keys, Is.EquivalentTo(new[] { "blogName", "Category", "Article" }));
    }
}
