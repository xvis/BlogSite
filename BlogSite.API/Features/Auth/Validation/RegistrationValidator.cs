using BlogSite.API.Features.Auth.Contracts;

namespace BlogSite.API.Features.Auth.Validation;

public static class RegistrationValidator
{
    public static Dictionary<string, string[]> Validate(RegisterRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.UserName))
        {
            errors[nameof(request.UserName)] = ["User name is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Email)
            || !request.Email.Contains('@')
            || !request.Email.EndsWith(".com", StringComparison.OrdinalIgnoreCase))
        {
            errors[nameof(request.Email)] = ["Enter a valid email address ending in .com."];
        }

        if (string.IsNullOrWhiteSpace(request.Password)
            || request.Password.Length < 8
            || !request.Password.Any(char.IsLetter)
            || !request.Password.Any(char.IsDigit)
            || request.Password.Any(character => !char.IsLetterOrDigit(character)))
        {
            errors[nameof(request.Password)] = ["Password must be at least 8 alphanumeric characters and contain both letters and digits."];
        }

        return errors;
    }
}
