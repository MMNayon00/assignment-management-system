using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Application.Common;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Security;

namespace Api.Auth;

/// <summary>
/// Supplies the current caller's identity to controllers. An interface so tests can
/// substitute an arbitrary user without constructing an HttpContext.
/// </summary>
public interface ICurrentUserAccessor
{
    /// <summary>The caller behind the request in flight. Throws if there is no valid token.</summary>
    CurrentUser Current { get; }
}

/// <summary>
/// Builds the immutable <see cref="CurrentUser"/> from the validated JWT claims. This is
/// the single point where HttpContext is read; services receive the result as an argument.
/// </summary>
public sealed class CurrentUserAccessor : ICurrentUserAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// Reads the claims out of the token and packs them into a CurrentUser.
    ///
    /// Safe to trust: the JWT middleware has already verified the signature and expiry
    /// before this runs, so these claims cannot have been tampered with by the client.
    /// </summary>
    public CurrentUser Current
    {
        get
        {
            var principal = _httpContextAccessor.HttpContext?.User
                ?? throw new ForbiddenException("No authenticated user.");

            // "sub" (subject) is the standard claim for the user id. The NameIdentifier
            // fallback covers the case where .NET has remapped the claim name.
            var idValue = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new ForbiddenException("Token is missing the subject claim.");

            var id = Guid.Parse(idValue);
            var email = principal.FindFirstValue(JwtRegisteredClaimNames.Email)
                ?? principal.FindFirstValue(ClaimTypes.Email)
                ?? string.Empty;
            // Non-nullable Parse on purpose: a validated token without a role claim means the
            // token issuer is broken, and failing loudly beats guessing a role.
            var role = Enum.Parse<UserRole>(principal.FindFirstValue(ClaimTypes.Role)!);

            // Custom claim, present only for students. TryParse keeps a malformed value from
            // throwing — the caller simply ends up with no class.
            Guid? classId = null;
            var classClaim = principal.FindFirstValue(JwtTokenService.ClassIdClaim);
            if (!string.IsNullOrWhiteSpace(classClaim) && Guid.TryParse(classClaim, out var parsed))
                classId = parsed;

            return new CurrentUser(id, email, role, classId);
        }
    }
}
