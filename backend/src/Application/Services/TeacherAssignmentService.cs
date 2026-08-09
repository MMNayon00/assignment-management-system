using Application.Abstractions;
using Application.Common;
using Application.Dtos.TeacherAssignments;
using Domain.Abstractions;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

/// <summary>
/// Manages the teacher-to-subject-and-class allocations that the rest of the system
/// uses as its permission table for teachers.
///
/// Creating one is where the consistency checks live: the user really is a teacher,
/// the subject really belongs to the class, and the pair is not already allocated.
/// </summary>
public sealed class TeacherAssignmentService : ITeacherAssignmentService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;

    public TeacherAssignmentService(IAppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<PagedResult<TeacherAssignmentDto>> ListAsync(PageQuery query, Guid? teacherId, CancellationToken ct = default)
    {
        var rows = _db.TeacherAssignments
            .Include(t => t.Teacher).Include(t => t.Subject).Include(t => t.Class)
            .AsQueryable();

        // Teachers call this filtered to their own id to find out what they may teach.
        if (teacherId is not null)
            rows = rows.Where(t => t.TeacherId == teacherId);

        var total = await rows.CountAsync(ct);
        // Materialised first, then projected in memory (rather than Select-ing in SQL)
        // because the included navigation properties are already loaded.
        var entities = await rows
            .OrderBy(t => t.Class.Name).ThenBy(t => t.Subject.Name)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);
        var items = entities.Select(Project).ToList();

        return new PagedResult<TeacherAssignmentDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<TeacherAssignmentDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _db.TeacherAssignments
            .Include(t => t.Teacher).Include(t => t.Subject).Include(t => t.Class)
            .FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw NotFoundException.For("TeacherAssignment", id);
        return Project(entity);
    }

    public async Task<TeacherAssignmentDto> CreateAsync(CreateTeacherAssignmentRequest request, CancellationToken ct = default)
    {
        var teacher = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.TeacherId, ct)
            ?? throw NotFoundException.For("Teacher", request.TeacherId);
        // Guard against allocating a subject to a student or admin account.
        if (teacher.Role != UserRole.Teacher)
            throw new BusinessRuleException("Only users with the Teacher role can be allocated to a subject.");

        var subject = await _db.Subjects.FirstOrDefaultAsync(s => s.Id == request.SubjectId, ct)
            ?? throw NotFoundException.For("Subject", request.SubjectId);

        if (!await _db.Classes.AnyAsync(c => c.Id == request.ClassId, ct))
            throw NotFoundException.For("Class", request.ClassId);

        // A subject belongs to exactly one class, so the allocation must match.
        if (subject.ClassId != request.ClassId)
            throw new BusinessRuleException("The chosen subject does not belong to the chosen class.");

        // The same teacher/subject/class triple must not be recorded twice.
        var exists = await _db.TeacherAssignments.AnyAsync(
            t => t.TeacherId == request.TeacherId && t.SubjectId == request.SubjectId && t.ClassId == request.ClassId, ct);
        if (exists)
            throw new BusinessRuleException("This teacher is already allocated to that subject and class.");

        var entity = new TeacherAssignment
        {
            Id = Guid.NewGuid(),
            TeacherId = request.TeacherId,
            SubjectId = request.SubjectId,
            ClassId = request.ClassId,
            CreatedAt = _clock.UtcNow
        };
        _db.TeacherAssignments.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(entity.Id, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _db.TeacherAssignments.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw NotFoundException.For("TeacherAssignment", id);

        _db.TeacherAssignments.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Entity -> DTO, flattening the three related names for display. Only safe on
    /// entities loaded with Include(); otherwise the navigations would be null.
    /// </summary>
    private static TeacherAssignmentDto Project(TeacherAssignment t) => new(
        t.Id,
        t.TeacherId, t.Teacher.FullName,
        t.SubjectId, t.Subject.Name,
        t.ClassId, t.Class.Name);
}
