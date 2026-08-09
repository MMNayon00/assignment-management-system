using Application.Abstractions;
using Application.Common;
using Application.Dtos.Users;
using Domain.Abstractions;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

/// <summary>
/// Admin user management: list, read, create, update, activate/deactivate.
///
/// Two rules are enforced throughout: emails are unique and always normalised to
/// lower case, and only students may carry a ClassId.
/// </summary>
public sealed class UserService : IUserService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IClock _clock;   // injected clock keeps timestamps testable

    public UserService(IAppDbContext db, IPasswordHasher hasher, IClock clock)
    {
        _db = db;
        _hasher = hasher;
        _clock = clock;
    }

    /// <summary>
    /// Builds the query in layers — filter, then count, then page — and only touches
    /// the database at the await points. Everything before CountAsync is just an
    /// expression tree, so the filters end up in a single SQL statement.
    /// </summary>
    public async Task<PagedResult<UserDto>> ListAsync(PageQuery query, string? role, CancellationToken ct = default)
    {
        var users = _db.Users.Include(u => u.Class).AsQueryable();

        // Optional role filter. An unparseable value is ignored rather than rejected,
        // so a stray ?role=foo returns everyone instead of erroring.
        if (!string.IsNullOrWhiteSpace(role) && Enum.TryParse<UserRole>(role, true, out var parsedRole))
            users = users.Where(u => u.Role == parsedRole);

        // Optional free-text search across name and email.
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            // Email needs no ToLower() — it is already stored lower-cased.
            users = users.Where(u => u.FullName.ToLower().Contains(term) || u.Email.Contains(term));
        }

        // Count before paging: the pager needs the total across all pages.
        var total = await users.CountAsync(ct);

        // Skip/Take is the actual pagination. OrderBy is required for it to be stable.
        var rows = await users
            .OrderBy(u => u.FullName)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResult<UserDto>
        {
            Items = rows.Select(Map).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<UserDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _db.Users.Include(u => u.Class).FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw NotFoundException.For("User", id);
        return Map(user);
    }

    /// <summary>
    /// Creates a user. Order matters: validate everything first, and only then build
    /// and save the entity, so a rejected request never leaves a half-written row.
    /// </summary>
    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        var role = ParseRole(request.Role);
        var email = request.Email.Trim().ToLower();   // normalise once, use everywhere

        // Friendly 409 instead of letting the database's unique index throw.
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new BusinessRuleException($"A user with email '{email}' already exists.");

        await ValidateClassForRoleAsync(role, request.ClassId, ct);

        var now = _clock.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = email,
            // The plaintext password is hashed here and then simply goes out of scope —
            // it is never stored, logged or returned.
            PasswordHash = _hasher.Hash(request.Password),
            Role = role,
            IsActive = true,
            // Defensive: silently drop a ClassId sent for a teacher or admin.
            ClassId = role == UserRole.Student ? request.ClassId : null,
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        // Re-read through GetAsync so the response includes the resolved class name.
        return await GetAsync(user.Id, ct);
    }

    /// <summary>
    /// Updates the editable fields. EF change tracking does the work: the entity is
    /// loaded, its properties are mutated, and SaveChangesAsync writes an UPDATE for
    /// exactly the columns that changed. No explicit Update() call is needed.
    /// </summary>
    public async Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw NotFoundException.For("User", id);

        var role = ParseRole(request.Role);
        await ValidateClassForRoleAsync(role, request.ClassId, ct);

        user.FullName = request.FullName.Trim();
        user.Role = role;
        // Demoting a student to teacher/admin clears the class link.
        user.ClassId = role == UserRole.Student ? request.ClassId : null;
        user.UpdatedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(ct);
        return await GetAsync(user.Id, ct);
    }

    /// <summary>
    /// The soft delete. Deactivated users stay in the database but are blocked at
    /// login by AuthService.
    /// </summary>
    public async Task<UserDto> SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw NotFoundException.For("User", id);

        user.IsActive = isActive;
        user.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await GetAsync(user.Id, ct);
    }

    /// <summary>
    /// Enforces the students-need-a-class rule, shared by create and update.
    /// Teachers and admins skip the check entirely — their ClassId is nulled by the caller.
    /// </summary>
    private async Task ValidateClassForRoleAsync(UserRole role, Guid? classId, CancellationToken ct)
    {
        if (role == UserRole.Student)
        {
            if (classId is null)
                throw new BusinessRuleException("Students must be assigned to a class.");
            // Guard against a stale or made-up class id before creating an orphan link.
            if (!await _db.Classes.AnyAsync(c => c.Id == classId, ct))
                throw NotFoundException.For("Class", classId);
        }
    }

    /// <summary>Role arrives as a string over JSON; convert it or reject the request.</summary>
    private static UserRole ParseRole(string role) =>
        Enum.TryParse<UserRole>(role, true, out var parsed)   // true = ignore case
            ? parsed
            : throw new BusinessRuleException($"'{role}' is not a valid role.");

    /// <summary>Entity -> DTO. Note PasswordHash is never copied across.</summary>
    private static UserDto Map(User u) => new(
        u.Id, u.FullName, u.Email, u.Role.ToString(), u.IsActive, u.ClassId, u.Class?.Name, u.CreatedAt);
}
