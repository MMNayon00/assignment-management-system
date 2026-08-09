using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Application.Abstractions;
using Domain.Abstractions;
using Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Security;

/// <summary>
/// Builds the signed JWT handed out at login.
///
/// A JWT is three parts: a header, a payload of "claims" (facts about the user), and
/// a signature over both. It is signed, not encrypted — anyone can read the claims,
/// but nobody without the key can change them without invalidating the signature.
/// That is why only ids and a role go in here, never anything secret.
/// </summary>
public sealed class JwtTokenService : IJwtTokenService
{
    // Custom (non-standard) claim carrying the student's class. Shared as a constant so
    // CurrentUserAccessor reads exactly the name written here.
    public const string ClassIdClaim = "classId";

    private readonly JwtOptions _options;
    private readonly IClock _clock;

    public JwtTokenService(IOptions<JwtOptions> options, IClock clock)
    {
        _options = options.Value;
        _clock = clock;
    }

    /// <summary>
    /// Assembles the claims, signs them, and returns the encoded token together with its
    /// expiry so the client knows when to log the user out.
    /// </summary>
    public (string Token, DateTime ExpiresAtUtc) CreateToken(User user)
    {
        var expiresAt = _clock.UtcNow.AddMinutes(_options.ExpiryMinutes);

        // The facts embedded in the token. "sub" (subject) is the standard claim for the
        // user id; the role is what [Authorize(Roles = ...)] checks against later.
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        // Students carry their class in the token, which spares every student request a
        // database lookup just to find out which class they belong to.
        if (user.ClassId is not null)
            claims.Add(new Claim(ClassIdClaim, user.ClassId.Value.ToString()));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        // HMAC-SHA256: symmetric signing, so the same secret signs here and verifies in
        // Program.cs. Fine because both are this one server.
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            // Valid from now until the expiry computed above.
            notBefore: _clock.UtcNow,
            expires: expiresAt,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
