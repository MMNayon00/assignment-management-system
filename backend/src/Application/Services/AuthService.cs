using Application.Abstractions;
using Application.Common;
using Application.Dtos.Auth;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

/// <summary>
/// Login and "who am I" logic.
///
/// It depends only on interfaces (database, hasher, token maker), so a unit test can
/// run the whole login path in memory without a real database or real crypto.
/// </summary>
public sealed class AuthService : IAuthService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;

    // Constructor injection: the DI container (see Application/DependencyInjection.cs)
    // supplies these implementations at runtime.
    public AuthService(IAppDbContext db, IPasswordHasher hasher, IJwtTokenService jwt)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
    }

    /// <summary>
    /// The login flow, step by step:
    ///   1. find the user by normalised email
    ///   2. check the password against the stored hash
    ///   3. refuse deactivated accounts
    ///   4. mint a JWT and return it with a copy of the profile
    /// </summary>
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        // Emails are stored trimmed and lower-cased, so normalise the input the same
        // way before comparing. Include(Class) so the response can show the class name.
        var user = await _db.Users
            .Include(u => u.Class)
            .FirstOrDefaultAsync(u => u.Email == request.Email.Trim().ToLower(), ct);

        // Same message whether the account is missing or the password is wrong, so the
        // endpoint does not reveal which emails exist.
        if (user is null || !_hasher.Verify(request.Password, user.PasswordHash))
            throw new ForbiddenException("Invalid email or password.");

        // Checked after the password on purpose: an attacker guessing emails learns
        // nothing extra from the "deactivated" message.
        if (!user.IsActive)
            throw new ForbiddenException("This account has been deactivated.");

        var (token, expiresAt) = _jwt.CreateToken(user);
        return new LoginResponse(token, expiresAt, ToProfile(user));
    }

    /// <summary>
    /// Returns the caller's own profile, read fresh from the database. Note it looks up
    /// by current.Id (which came from the verified token) rather than trusting any id
    /// supplied in the request — so this endpoint can never read someone else's profile.
    /// </summary>
    public async Task<UserProfile> GetProfileAsync(CurrentUser current, CancellationToken ct = default)
    {
        var user = await _db.Users
            .Include(u => u.Class)
            .FirstOrDefaultAsync(u => u.Id == current.Id, ct)
            // Only reachable if the account was deleted while a token was still valid.
            ?? throw NotFoundException.For("User", current.Id);

        return ToProfile(user);
    }

    /// <summary>
    /// Entity -> DTO conversion. Deliberately drops PasswordHash and flattens the class
    /// name, so the shape the API returns is decided in exactly one place.
    /// </summary>
    private static UserProfile ToProfile(User user) => new(
        user.Id,
        user.FullName,
        user.Email,
        user.Role.ToString(),   // enum sent as a readable string ("Teacher"), not a number
        user.ClassId,
        user.Class?.Name);      // null for teachers/admins, who have no class
}
