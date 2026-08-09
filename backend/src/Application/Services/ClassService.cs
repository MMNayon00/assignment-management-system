using Application.Abstractions;
using Application.Common;
using Application.Dtos.Classes;
using Domain.Abstractions;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

/// <summary>
/// CRUD for classes. Follows the same shape as the other catalogue services:
/// build a filtered query, count, page, project to DTOs — and on writes, validate
/// uniqueness first, then mutate, then save.
/// </summary>
public sealed class ClassService : IClassService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;

    public ClassService(IAppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<PagedResult<ClassDto>> ListAsync(PageQuery query, CancellationToken ct = default)
    {
        // AsQueryable() lets the filters below be composed before any SQL is sent.
        var classes = _db.Classes.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            classes = classes.Where(c => c.Name.ToLower().Contains(term) || c.Code.ToLower().Contains(term));
        }

        // Total across all pages, needed by the pager.
        var total = await classes.CountAsync(ct);
        var items = await classes
            .OrderBy(c => c.Name)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            // Projecting inside the query turns the counts into SQL sub-selects — the child
            // rows themselves are never loaded into memory.
            .Select(c => new ClassDto(c.Id, c.Name, c.Code, c.Subjects.Count, c.Students.Count))
            .ToListAsync(ct);

        return new PagedResult<ClassDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<ClassDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var dto = await _db.Classes
            .Where(c => c.Id == id)
            .Select(c => new ClassDto(c.Id, c.Name, c.Code, c.Subjects.Count, c.Students.Count))
            .FirstOrDefaultAsync(ct);
        return dto ?? throw NotFoundException.For("Class", id);
    }

    public async Task<ClassDto> CreateAsync(CreateClassRequest request, CancellationToken ct = default)
    {
        // Codes are normalised to upper case so "g9a" and "G9A" cannot both exist.
        var code = request.Code.Trim().ToUpper();
        if (await _db.Classes.AnyAsync(c => c.Code == code, ct))
            throw new BusinessRuleException($"A class with code '{code}' already exists.");

        var now = _clock.UtcNow;
        var entity = new Class
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Code = code,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.Classes.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(entity.Id, ct);
    }

    public async Task<ClassDto> UpdateAsync(Guid id, UpdateClassRequest request, CancellationToken ct = default)
    {
        var entity = await _db.Classes.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw NotFoundException.For("Class", id);

        var code = request.Code.Trim().ToUpper();
        // Same uniqueness check as create, but excluding this row so re-saving an unchanged code is fine.
        if (await _db.Classes.AnyAsync(c => c.Code == code && c.Id != id, ct))
            throw new BusinessRuleException($"A class with code '{code}' already exists.");

        entity.Name = request.Name.Trim();
        entity.Code = code;
        entity.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await GetAsync(entity.Id, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _db.Classes.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw NotFoundException.For("Class", id);

        // Deliberately no cascade: silently deleting a class full of students and their
        // work would be far worse than making the admin clear it out first.
        if (await _db.Subjects.AnyAsync(s => s.ClassId == id, ct) ||
            await _db.Users.AnyAsync(u => u.ClassId == id, ct))
            throw new BusinessRuleException("This class still has subjects or students and cannot be deleted.");

        _db.Classes.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }
}
