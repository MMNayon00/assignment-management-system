using Application.Abstractions;
using Application.Common;
using Application.Dtos.Users;
using Domain.Abstractions;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public sealed class UserService : IUserService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IClock _clock;

    public UserService(IAppDbContext db, IPasswordHasher hasher, IClock clock)
    {
        _db = db;
        _hasher = hasher;
        _clock = clock;
    }

    public async Task<PagedResult<UserDto>> ListAsync(PageQuery query, string? role, CancellationToken ct = default)
    {
        var users = _db.Users.Include(u => u.Class).AsQueryable();

        if (!string.IsNullOrWhiteSpace(role) && Enum.TryParse<UserRole>(role, true, out var parsedRole))
            users = users.Where(u => u.Role == parsedRole);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            users = users.Where(u => u.FullName.ToLower().Contains(term) || u.Email.Contains(term));
        }

        var total = await users.CountAsync(ct);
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

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        var role = ParseRole(request.Role);
        var email = request.Email.Trim().ToLower();

        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new BusinessRuleException($"A user with email '{email}' already exists.");

        await ValidateClassForRoleAsync(role, request.ClassId, ct);

        var now = _clock.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = _hasher.Hash(request.Password),
            Role = role,
            IsActive = true,
            ClassId = role == UserRole.Student ? request.ClassId : null,
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(user.Id, ct);
    }

    public async Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw NotFoundException.For("User", id);

        var role = ParseRole(request.Role);
        await ValidateClassForRoleAsync(role, request.ClassId, ct);

        user.FullName = request.FullName.Trim();
        user.Role = role;
        user.ClassId = role == UserRole.Student ? request.ClassId : null;
        user.UpdatedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(ct);
        return await GetAsync(user.Id, ct);
    }

    public async Task<UserDto> SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw NotFoundException.For("User", id);

        user.IsActive = isActive;
        user.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await GetAsync(user.Id, ct);
    }

    private async Task ValidateClassForRoleAsync(UserRole role, Guid? classId, CancellationToken ct)
    {
        if (role == UserRole.Student)
        {
            if (classId is null)
                throw new BusinessRuleException("Students must be assigned to a class.");
            if (!await _db.Classes.AnyAsync(c => c.Id == classId, ct))
                throw NotFoundException.For("Class", classId);
        }
    }

    private static UserRole ParseRole(string role) =>
        Enum.TryParse<UserRole>(role, true, out var parsed)
            ? parsed
            : throw new BusinessRuleException($"'{role}' is not a valid role.");

    private static UserDto Map(User u) => new(
        u.Id, u.FullName, u.Email, u.Role.ToString(), u.IsActive, u.ClassId, u.Class?.Name, u.CreatedAt);
}
