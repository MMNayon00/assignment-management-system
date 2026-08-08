namespace Application.Dtos.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed record LoginResponse(string Token, DateTime ExpiresAtUtc, UserProfile User);

public sealed record UserProfile(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    Guid? ClassId,
    string? ClassName);
