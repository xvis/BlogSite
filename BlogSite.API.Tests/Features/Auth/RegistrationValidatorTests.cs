using BlogSite.API.Features.Auth.Contracts;
using BlogSite.API.Features.Auth.Validation;
using NUnit.Framework;

namespace BlogSite.API.Tests.Features.Auth;

[TestFixture]
public sealed class RegistrationValidatorTests
{
    [Test]
    public void Validate_ValidRegistration_ReturnsNoErrors()
    {
        var errors = RegistrationValidator.Validate(
            new RegisterRequest("asha", "asha@example.com", "Password123"));

        Assert.That(errors, Is.Empty);
    }

    [TestCase("", "UserName")]
    [TestCase("not-an-email", "Email")]
    [TestCase("asha@example.org", "Email")]
    [TestCase("short7", "Password")]
    [TestCase("passwordonly", "Password")]
    [TestCase("12345678", "Password")]
    [TestCase("Password123!", "Password")]
    public void Validate_InvalidFields_ReturnsExpectedFieldError(string input, string expectedField)
    {
        var request = input switch
        {
            "" => new RegisterRequest(" ", "asha@example.com", "Password123"),
            "not-an-email" => new RegisterRequest("asha", input, "Password123"),
            "asha@example.org" => new RegisterRequest("asha", input, "Password123"),
            _ => new RegisterRequest("asha", "asha@example.com", input)
        };

        var errors = RegistrationValidator.Validate(request);

        Assert.That(errors, Does.ContainKey(expectedField));
    }

    [Test]
    public void Validate_MissingRequiredFields_ReturnsErrorsForAllFields()
    {
        var errors = RegistrationValidator.Validate(new RegisterRequest(null, null, null));

        Assert.That(errors.Keys, Is.EquivalentTo(new[] { "UserName", "Email", "Password" }));
    }

    [TestCase("reader@domain.com")]
    [TestCase("reader@domain.COM")]
    public void Validate_ComDomainIsCaseInsensitive(string email)
    {
        var errors = RegistrationValidator.Validate(new RegisterRequest("reader", email, "reader123"));

        Assert.That(errors, Is.Empty);
    }
}
