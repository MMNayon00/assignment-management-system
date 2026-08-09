using Domain.Entities;

namespace Application.Abstractions;

/// <summary>
/// Mints the signed JWT returned at login. Declared here as an interface so the
/// Application layer can issue tokens without referencing the signing library;
/// Infrastructure's JwtTokenService supplies the real implementation.
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Builds a token carrying the user's id, email, role and class, plus the moment
    /// it expires (handed to the client so the UI can log out on its own).
    /// </summary>
    (string Token, DateTime ExpiresAtUtc) CreateToken(User user);
}
