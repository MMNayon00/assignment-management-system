using Application.Common;
using Application.Dtos.Users;

namespace Application.Services;

/// <summary>
/// Admin-only user administration. Every method here is reachable only through
/// UsersController, which is gated to the Admin role.
/// </summary>
public interface IUserService
{
    /// <summary>Paged, searchable user list, optionally narrowed to one role.</summary>
    Task<PagedResult<UserDto>> ListAsync(PageQuery query, string? role, CancellationToken ct = default);

    /// <summary>One user by id. Throws NotFound if the id does not exist.</summary>
    Task<UserDto> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>Creates an account, hashing the supplied password before storing it.</summary>
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct = default);

    /// <summary>Updates name/role/class. Email and password are intentionally not editable here.</summary>
    Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken ct = default);

    /// <summary>
    /// Enables or disables an account. Used instead of deletion so historical
    /// assignments and submissions keep pointing at a real user.
    /// </summary>
    Task<UserDto> SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default);
}
