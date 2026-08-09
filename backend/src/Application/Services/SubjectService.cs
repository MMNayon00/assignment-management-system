using Application.Abstractions;
using Application.Common;
using Application.Dtos.Subjects;
using Domain.Abstractions;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

/// <summary>
/// CRUD for subjects. Two rules run through all of it: the target class must exist,
/// and a subject code must be unique *within* its class (two classes can each have
/// their own "PHY").
/// </summary>
public sealed class SubjectService : ISubjectService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;

    public SubjectService(IAppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<PagedResult<SubjectDto>> ListAsync(PageQuery query, Guid? classId, CancellationToken ct = default)
    {
        var subjects = _db.Subjects.Include(s => s.Class).AsQueryable();

        // Optional filter used by the UI to show one class's subjects.
        if (classId is not null)
            subjects = subjects.Where(s => s.ClassId == classId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            subjects = subjects.Where(s => s.Name.ToLower().Contains(term) || s.Code.ToLower().Contains(term));
        }

        var total = await subjects.CountAsync(ct);
        var items = await subjects
            // Group by class in the listing, then alphabetically inside each class.
            .OrderBy(s => s.Class.Name).ThenBy(s => s.Name)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(s => new SubjectDto(s.Id, s.Name, s.Code, s.ClassId, s.Class.Name))
            .ToListAsync(ct);

        return new PagedResult<SubjectDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<SubjectDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var dto = await _db.Subjects
            .Where(s => s.Id == id)
            .Select(s => new SubjectDto(s.Id, s.Name, s.Code, s.ClassId, s.Class.Name))
            .FirstOrDefaultAsync(ct);
        return dto ?? throw NotFoundException.For("Subject", id);
    }

    public async Task<SubjectDto> CreateAsync(CreateSubjectRequest request, CancellationToken ct = default)
    {
        // The parent class must exist before we can attach a subject to it.
        if (!await _db.Classes.AnyAsync(c => c.Id == request.ClassId, ct))
            throw NotFoundException.For("Class", request.ClassId);

        var code = request.Code.Trim().ToUpper();
        // Uniqueness is scoped to the class, not global.
        if (await _db.Subjects.AnyAsync(s => s.ClassId == request.ClassId && s.Code == code, ct))
            throw new BusinessRuleException($"Subject code '{code}' is already used in this class.");

        var now = _clock.UtcNow;
        var entity = new Subject
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Code = code,
            ClassId = request.ClassId,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.Subjects.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(entity.Id, ct);
    }

    public async Task<SubjectDto> UpdateAsync(Guid id, UpdateSubjectRequest request, CancellationToken ct = default)
    {
        var entity = await _db.Subjects.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw NotFoundException.For("Subject", id);

        if (!await _db.Classes.AnyAsync(c => c.Id == request.ClassId, ct))
            throw NotFoundException.For("Class", request.ClassId);

        var code = request.Code.Trim().ToUpper();
        if (await _db.Subjects.AnyAsync(s => s.ClassId == request.ClassId && s.Code == code && s.Id != id, ct))
            throw new BusinessRuleException($"Subject code '{code}' is already used in this class.");

        entity.Name = request.Name.Trim();
        entity.Code = code;
        entity.ClassId = request.ClassId;
        entity.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await GetAsync(entity.Id, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _db.Subjects.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw NotFoundException.For("Subject", id);

        // Refuse the delete while anything still references this subject.
        if (await _db.Assignments.AnyAsync(a => a.SubjectId == id, ct) ||
            await _db.TeacherAssignments.AnyAsync(t => t.SubjectId == id, ct))
            throw new BusinessRuleException("This subject is referenced by assignments or teacher allocations and cannot be deleted.");

        _db.Subjects.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }
}
