// DTOs for admin user management.
//
// There are three separate shapes on purpose:
//   UserDto           - what we send back (no password, class name resolved for display)
//   CreateUserRequest - what is needed to make a user (includes the plaintext password once)
//   UpdateUserRequest - what may be changed later (note: no email, no password)
// Keeping them apart stops a client from smuggling in fields it should not control.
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
