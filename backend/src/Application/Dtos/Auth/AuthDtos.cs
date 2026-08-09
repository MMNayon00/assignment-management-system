// DTOs (data transfer objects) for the login flow.
//
// Why records: they are immutable and compare by value, which is exactly what a
// request/response payload wants. Each one maps 1:1 to a JSON body on the wire.
//
// Nothing here exposes a password hash - what the API returns is deliberately a
// narrower shape than the User entity.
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
