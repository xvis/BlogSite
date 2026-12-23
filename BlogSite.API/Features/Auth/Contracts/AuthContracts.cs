namespace BlogSite.API.Features.Auth.Contracts;

public sealed record RegisterRequest(string? UserName, string? Email, string? Password);

public sealed record RegistrationResponse(string Id, string UserName, string Email);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAtUtc);
