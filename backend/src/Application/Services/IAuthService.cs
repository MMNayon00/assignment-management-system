using Application.Common;
using Application.Dtos.Auth;

namespace Application.Services;

/// <summary>
/// Everything to do with proving who the caller is: exchanging credentials for a
/// token, and reading back the profile of whoever holds that token.
/// </summary>
public interface IAuthService
{
    /// <summary>Validates email + password and returns a signed JWT. Throws Forbidden if either is wrong.</summary>
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);

    /// <summary>
    /// Re-reads the caller's own record from the database. Used on page refresh so the
    /// UI shows current data rather than whatever was baked into the token at login.
    /// </summary>
    Task<UserProfile> GetProfileAsync(CurrentUser current, CancellationToken ct = default);
}
