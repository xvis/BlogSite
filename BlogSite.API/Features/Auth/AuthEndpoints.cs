using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BlogSite.API.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace BlogSite.API.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1.0/blogsite/user")
            .WithTags("Users");

        group.MapPost("/register", Register)
            .WithName("RegisterUser")
            .WithSummary("Register a new blog-site user.")
            .Produces<RegistrationResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPost("/login", Login)
            .WithName("LoginUser")
            .WithSummary("Authenticate and receive a bearer access token.")
            .Produces<LoginResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return endpoints;
    }

    private static async Task<IResult> Register(
        RegisterRequest request,
        UserManager<ApplicationUser> userManager,
        CancellationToken cancellationToken)
    {
        var errors = RegistrationValidator.Validate(request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var user = new ApplicationUser
        {
            UserName = request.UserName!.Trim(),
            Email = request.Email!.Trim()
        };

        var result = await userManager.CreateAsync(user, request.Password!);
        if (!result.Succeeded)
        {
            var identityErrors = result.Errors
                .GroupBy(error => error.Code, error => error.Description)
                .ToDictionary(group => group.Key, group => group.ToArray());
            return Results.ValidationProblem(identityErrors);
        }

        return Results.Created($"/api/v1.0/blogsite/user/{user.Id}", new RegistrationResponse(user.Id, user.UserName!, user.Email!));
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["credentials"] = ["Email and password are required."]
            });
        }

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            return Results.Problem(
                title: "Invalid credentials",
                detail: "The email or password is incorrect.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var key = configuration["Jwt:Key"]!;
        var issuer = configuration["Jwt:Issuer"]!;
        var audience = configuration["Jwt:Audience"]!;
        var expiresAt = DateTime.UtcNow.AddHours(1);
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer,
            audience,
            [new Claim(ClaimTypes.NameIdentifier, user.Id), new Claim(ClaimTypes.Name, user.UserName!)],
            expires: expiresAt,
            signingCredentials: credentials);

        return Results.Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), expiresAt));
    }
}

public sealed record RegisterRequest(string? UserName, string? Email, string? Password);

public sealed record RegistrationResponse(string Id, string UserName, string Email);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAtUtc);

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
