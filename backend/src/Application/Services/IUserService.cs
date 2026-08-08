using Application.Common;
using Application.Dtos.Users;

namespace Application.Services;

public interface IUserService
{
    Task<PagedResult<UserDto>> ListAsync(PageQuery query, string? role, CancellationToken ct = default);
    Task<UserDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken ct = default);
    Task<UserDto> SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default);
}
