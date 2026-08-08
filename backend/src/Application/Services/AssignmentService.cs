using Application.Abstractions;
using Application.Common;
using Application.Dtos.Assignments;
using Domain.Abstractions;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public sealed class AssignmentService : IAssignmentService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;

    public AssignmentService(IAppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<PagedResult<AssignmentDto>> ListAsync(CurrentUser current, AssignmentListQuery query, CancellationToken ct = default)
    {
        var q = _db.Assignments
            .Include(a => a.Class).Include(a => a.Subject).Include(a => a.CreatedByTeacher)
            .Include(a => a.Submissions)
            .AsQueryable();

        // Teachers only ever see assignments for the class/subject pairs they are allocated to.
        if (current.IsTeacher)
        {
            var teacherId = current.Id;
            q = q.Where(a => _db.TeacherAssignments.Any(t =>
                t.TeacherId == teacherId && t.ClassId == a.ClassId && t.SubjectId == a.SubjectId));
        }

        if (query.ClassId is not null) q = q.Where(a => a.ClassId == query.ClassId);
        if (query.SubjectId is not null) q = q.Where(a => a.SubjectId == query.SubjectId);
        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<AssignmentStatus>(query.Status, true, out var st))
            q = q.Where(a => a.Status == st);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(a => a.Title.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var rows = await q
            .OrderByDescending(a => a.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResult<AssignmentDto>
        {
            Items = rows.Select(Map).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<AssignmentDto> GetAsync(CurrentUser current, Guid id, CancellationToken ct = default)
    {
        var assignment = await LoadWithRefsAsync(id, ct);
        if (current.IsTeacher)
            await EnsureTeacherOwnsAsync(current.Id, assignment, ct);
        return Map(assignment);
    }

    public async Task<PagedResult<StudentAssignmentDto>> ListForStudentAsync(CurrentUser current, AssignmentListQuery query, CancellationToken ct = default)
    {
        if (current.ClassId is null)
            throw new BusinessRuleException("This student is not assigned to a class.");

        // Rules 1: only published assignments, and only for the student's own class.
        var q = _db.Assignments
            .Include(a => a.Subject).Include(a => a.Class)
            .Where(a => a.Status == AssignmentStatus.Published && a.ClassId == current.ClassId);

        if (query.SubjectId is not null) q = q.Where(a => a.SubjectId == query.SubjectId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(a => a.Title.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var rows = await q
            .OrderBy(a => a.Deadline)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        var ids = rows.Select(a => a.Id).ToList();
        var mySubs = await _db.Submissions
            .Where(s => s.StudentId == current.Id && ids.Contains(s.AssignmentId))
            .ToListAsync(ct);

        var items = rows.Select(a =>
        {
            var sub = mySubs.FirstOrDefault(s => s.AssignmentId == a.Id);
            return MapForStudent(a, sub);
        }).ToList();

        return new PagedResult<StudentAssignmentDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<StudentAssignmentDto> GetForStudentAsync(CurrentUser current, Guid id, CancellationToken ct = default)
    {
        var assignment = await _db.Assignments
            .Include(a => a.Subject).Include(a => a.Class)
            .FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw NotFoundException.For("Assignment", id);

        if (assignment.Status != AssignmentStatus.Published || assignment.ClassId != current.ClassId)
            throw new ForbiddenException("You do not have access to this assignment.");

        var sub = await _db.Submissions
            .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == current.Id, ct);

        return MapForStudent(assignment, sub);
    }

    public async Task<AssignmentDto> CreateAsync(CurrentUser current, CreateAssignmentRequest request, CancellationToken ct = default)
    {
        // Rule 6: a teacher may only create assignments for pairs they are allocated to.
        if (!await TeacherTeachesAsync(current.Id, request.ClassId, request.SubjectId, ct))
            throw new ForbiddenException("You are not allocated to teach this subject for this class.");

        var subject = await _db.Subjects.FirstOrDefaultAsync(s => s.Id == request.SubjectId, ct)
            ?? throw NotFoundException.For("Subject", request.SubjectId);
        if (subject.ClassId != request.ClassId)
            throw new BusinessRuleException("The subject does not belong to the selected class.");

        var now = _clock.UtcNow;
        var entity = new Assignment
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Deadline = DateTime.SpecifyKind(request.Deadline, DateTimeKind.Utc),
            MaxMarks = request.MaxMarks,
            Status = AssignmentStatus.Draft,
            ClassId = request.ClassId,
            SubjectId = request.SubjectId,
            CreatedByTeacherId = current.Id,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.Assignments.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(current, entity.Id, ct);
    }

    public async Task<AssignmentDto> UpdateAsync(CurrentUser current, Guid id, UpdateAssignmentRequest request, CancellationToken ct = default)
    {
        var assignment = await LoadWithRefsAsync(id, ct);
        await EnsureTeacherOwnsAsync(current.Id, assignment, ct);

        assignment.Title = request.Title.Trim();
        assignment.Description = request.Description.Trim();
        assignment.Deadline = DateTime.SpecifyKind(request.Deadline, DateTimeKind.Utc);
        assignment.MaxMarks = request.MaxMarks;
        assignment.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Map(assignment);
    }

    public async Task<AssignmentDto> PublishAsync(CurrentUser current, Guid id, CancellationToken ct = default)
    {
        var assignment = await LoadWithRefsAsync(id, ct);
        await EnsureTeacherOwnsAsync(current.Id, assignment, ct);

        assignment.Status = AssignmentStatus.Published;
        assignment.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Map(assignment);
    }

    public async Task DeleteAsync(CurrentUser current, Guid id, CancellationToken ct = default)
    {
        var assignment = await LoadWithRefsAsync(id, ct);
        await EnsureTeacherOwnsAsync(current.Id, assignment, ct);

        // Rule 8: never destroy submitted student work as a side effect of a delete.
        if (await _db.Submissions.AnyAsync(s => s.AssignmentId == id, ct))
            throw new BusinessRuleException("This assignment already has submissions and cannot be deleted.");

        _db.Assignments.Remove(assignment);
        await _db.SaveChangesAsync(ct);
    }

    private async Task<Assignment> LoadWithRefsAsync(Guid id, CancellationToken ct) =>
        await _db.Assignments
            .Include(a => a.Class).Include(a => a.Subject).Include(a => a.CreatedByTeacher)
            .Include(a => a.Submissions)
            .FirstOrDefaultAsync(a => a.Id == id, ct)
        ?? throw NotFoundException.For("Assignment", id);

    private Task<bool> TeacherTeachesAsync(Guid teacherId, Guid classId, Guid subjectId, CancellationToken ct) =>
        _db.TeacherAssignments.AnyAsync(
            t => t.TeacherId == teacherId && t.ClassId == classId && t.SubjectId == subjectId, ct);

    private async Task EnsureTeacherOwnsAsync(Guid teacherId, Assignment assignment, CancellationToken ct)
    {
        if (!await TeacherTeachesAsync(teacherId, assignment.ClassId, assignment.SubjectId, ct))
            throw new ForbiddenException("You are not allocated to teach this subject for this class.");
    }

    private AssignmentDto Map(Assignment a) => new(
        a.Id, a.Title, a.Description, a.Deadline, a.MaxMarks, a.Status.ToString(),
        a.ClassId, a.Class.Name, a.SubjectId, a.Subject.Name,
        a.CreatedByTeacherId, a.CreatedByTeacher.FullName,
        a.Submissions.Count, a.CreatedAt);

    private StudentAssignmentDto MapForStudent(Assignment a, Submission? sub) => new(
        a.Id, a.Title, a.Description, a.Deadline, a.MaxMarks,
        a.Subject.Name, a.Class.Name,
        _clock.UtcNow > a.Deadline,
        sub is not null,
        sub?.Status.ToString(),
        sub?.Marks);
}
