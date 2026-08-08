using Application.Common;
using Application.Dtos.Auth;

namespace Application.Services;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<UserProfile> GetProfileAsync(CurrentUser current, CancellationToken ct = default);
}
