using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Application.Common;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Security;

namespace Api.Auth;

public interface ICurrentUserAccessor
{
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

    public CurrentUser Current
    {
        get
        {
            var principal = _httpContextAccessor.HttpContext?.User
                ?? throw new ForbiddenException("No authenticated user.");

            var idValue = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new ForbiddenException("Token is missing the subject claim.");

            var id = Guid.Parse(idValue);
            var email = principal.FindFirstValue(JwtRegisteredClaimNames.Email)
                ?? principal.FindFirstValue(ClaimTypes.Email)
                ?? string.Empty;
            var role = Enum.Parse<UserRole>(principal.FindFirstValue(ClaimTypes.Role)!);

            Guid? classId = null;
            var classClaim = principal.FindFirstValue(JwtTokenService.ClassIdClaim);
            if (!string.IsNullOrWhiteSpace(classClaim) && Guid.TryParse(classClaim, out var parsed))
                classId = parsed;

            return new CurrentUser(id, email, role, classId);
        }
    }
}
