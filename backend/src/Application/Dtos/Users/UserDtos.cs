namespace Application.Dtos.Users;

public sealed record UserDto(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    Guid? ClassId,
    string? ClassName,
    DateTime CreatedAt);

public sealed record CreateUserRequest(
    string FullName,
    string Email,
    string Password,
    string Role,
    Guid? ClassId);

public sealed record UpdateUserRequest(
    string FullName,
    string Role,
    Guid? ClassId);
