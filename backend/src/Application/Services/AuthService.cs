using Application.Abstractions;
using Application.Common;
using Application.Dtos.Auth;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;

    public AuthService(IAppDbContext db, IPasswordHasher hasher, IJwtTokenService jwt)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await _db.Users
            .Include(u => u.Class)
            .FirstOrDefaultAsync(u => u.Email == request.Email.Trim().ToLower(), ct);

        // Same message whether the account is missing or the password is wrong, so the
        // endpoint does not reveal which emails exist.
        if (user is null || !_hasher.Verify(request.Password, user.PasswordHash))
            throw new ForbiddenException("Invalid email or password.");

        if (!user.IsActive)
            throw new ForbiddenException("This account has been deactivated.");

        var (token, expiresAt) = _jwt.CreateToken(user);
        return new LoginResponse(token, expiresAt, ToProfile(user));
    }

    public async Task<UserProfile> GetProfileAsync(CurrentUser current, CancellationToken ct = default)
    {
        var user = await _db.Users
            .Include(u => u.Class)
            .FirstOrDefaultAsync(u => u.Id == current.Id, ct)
            ?? throw NotFoundException.For("User", current.Id);

        return ToProfile(user);
    }

    private static UserProfile ToProfile(User user) => new(
        user.Id,
        user.FullName,
        user.Email,
        user.Role.ToString(),
        user.ClassId,
        user.Class?.Name);
}
