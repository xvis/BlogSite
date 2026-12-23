using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace BlogSite.Auth;

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1.0/blogsite/user").WithTags("Users");
        group.MapPost("/register", Register).WithName("RegisterUser").Produces<RegistrationResponse>(201).ProducesValidationProblem();
        group.MapPost("/login", Login).WithName("LoginUser").Produces<LoginResponse>().ProducesProblem(401);
        return group;
    }

    private static async Task<IResult> Register(RegisterRequest request, UserManager<ApplicationUser> users)
    {
        var errors = RegistrationValidator.Validate(request);
        if (errors.Count > 0) return Results.ValidationProblem(errors);

        var user = new ApplicationUser { UserName = request.UserName!.Trim(), Email = request.Email!.Trim() };
        var result = await users.CreateAsync(user, request.Password!);
        if (!result.Succeeded)
        {
            var identityErrors = result.Errors.GroupBy(error => error.Code, error => error.Description).ToDictionary(group => group.Key, group => group.ToArray());
            return Results.ValidationProblem(identityErrors);
        }

        return Results.Created($"/api/v1.0/blogsite/user/{user.Id}", new RegistrationResponse(user.Id, user.UserName!, user.Email!));
    }

    private static async Task<IResult> Login(LoginRequest request, UserManager<ApplicationUser> users, IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["credentials"] = ["Email and password are required."] });

        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !await users.CheckPasswordAsync(user, request.Password))
            return Results.Problem(title: "Invalid credentials", detail: "The email or password is incorrect.", statusCode: 401);

        var key = configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is not configured.");
        var issuer = configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer is not configured.");
        var audience = configuration["Jwt:Audience"] ?? throw new InvalidOperationException("Jwt:Audience is not configured.");
        var expiresAt = DateTime.UtcNow.AddHours(1);
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(issuer, audience,
            [new Claim(ClaimTypes.NameIdentifier, user.Id), new Claim(ClaimTypes.Name, user.UserName!)],
            expires: expiresAt, signingCredentials: credentials);

        return Results.Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), expiresAt));
    }
}
