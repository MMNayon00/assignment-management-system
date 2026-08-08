using Application.Abstractions;
using Application.Common;
using Application.Dtos.Submissions;
using Domain.Abstractions;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public sealed class SubmissionService : ISubmissionService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly ISettingsService _settings;

    public SubmissionService(IAppDbContext db, IClock clock, ISettingsService settings)
    {
        _db = db;
        _clock = clock;
        _settings = settings;
    }

    public async Task<SubmissionDto> SubmitAsync(CurrentUser current, Guid assignmentId, CreateSubmissionRequest request, CancellationToken ct = default)
    {
        var assignment = await _db.Assignments.FirstOrDefaultAsync(a => a.Id == assignmentId, ct)
            ?? throw NotFoundException.For("Assignment", assignmentId);

        if (assignment.Status != AssignmentStatus.Published || assignment.ClassId != current.ClassId)
            throw new ForbiddenException("You cannot submit to this assignment.");

        // Rule 2: one submission per (assignment, student). The database also enforces this,
        // but the pre-check gives a friendly 409 instead of a raw constraint violation.
        if (await _db.Submissions.AnyAsync(s => s.AssignmentId == assignmentId && s.StudentId == current.Id, ct))
            throw new BusinessRuleException("You have already submitted this assignment.");

        var now = _clock.UtcNow;
        var submission = new Submission
        {
            Id = Guid.NewGuid(),
            AssignmentId = assignmentId,
            StudentId = current.Id,
            AnswerText = request.AnswerText.Trim(),
            FileUrl = string.IsNullOrWhiteSpace(request.FileUrl) ? null : request.FileUrl.Trim(),
            SubmittedAt = now,
            IsLate = now > assignment.Deadline, // Rule 3: late submissions are accepted but flagged.
            Status = SubmissionStatus.Submitted,
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.Submissions.Add(submission);
        await _db.SaveChangesAsync(ct);
        return await LoadDtoAsync(submission.Id, ct);
    }

    public async Task<SubmissionDto> UpdateAsync(CurrentUser current, Guid submissionId, UpdateSubmissionRequest request, CancellationToken ct = default)
    {
        var submission = await _db.Submissions
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.Id == submissionId, ct)
            ?? throw NotFoundException.For("Submission", submissionId);

        if (submission.StudentId != current.Id)
            throw new ForbiddenException("You can only edit your own submission.");

        var afterDeadline = _clock.UtcNow > submission.Assignment.Deadline;

        // Rule 5: a returned submission grants exactly one further edit, even past the deadline.
        if (submission.Status == SubmissionStatus.ReturnedForResubmission)
        {
            submission.Status = SubmissionStatus.Submitted;
        }
        else
        {
            // Rule 4: otherwise editing requires both the admin flag AND a pre-deadline moment.
            if (!await _settings.IsSubmissionEditAllowedAsync(ct))
                throw new BusinessRuleException("Editing submissions is currently disabled.");
            if (afterDeadline)
                throw new BusinessRuleException("The deadline has passed; this submission can no longer be edited.");
        }

        submission.AnswerText = request.AnswerText.Trim();
        submission.FileUrl = string.IsNullOrWhiteSpace(request.FileUrl) ? null : request.FileUrl.Trim();
        submission.IsLate = _clock.UtcNow > submission.Assignment.Deadline;
        submission.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await LoadDtoAsync(submission.Id, ct);
    }

    public async Task<PagedResult<SubmissionDto>> ListForAssignmentAsync(CurrentUser current, Guid assignmentId, PageQuery query, CancellationToken ct = default)
    {
        var assignment = await _db.Assignments.FirstOrDefaultAsync(a => a.Id == assignmentId, ct)
            ?? throw NotFoundException.For("Assignment", assignmentId);

        // Rule 6: teachers may only read submissions for pairs they teach; admins see everything.
        if (current.IsTeacher)
            await EnsureTeacherOwnsAsync(current.Id, assignment, ct);

        var q = _db.Submissions
            .Include(s => s.Assignment).Include(s => s.Student)
            .Where(s => s.AssignmentId == assignmentId);

        var total = await q.CountAsync(ct);
        var rows = await q
            .OrderBy(s => s.Student.FullName)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return Paged(rows, query, total);
    }

    public async Task<PagedResult<SubmissionDto>> ListMineAsync(CurrentUser current, PageQuery query, CancellationToken ct = default)
    {
        var q = _db.Submissions
            .Include(s => s.Assignment).Include(s => s.Student)
            .Where(s => s.StudentId == current.Id);

        var total = await q.CountAsync(ct);
        var rows = await q
            .OrderByDescending(s => s.SubmittedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return Paged(rows, query, total);
    }

    public async Task<SubmissionDto> GradeAsync(CurrentUser current, Guid submissionId, GradeSubmissionRequest request, CancellationToken ct = default)
    {
        var submission = await _db.Submissions
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.Id == submissionId, ct)
            ?? throw NotFoundException.For("Submission", submissionId);

        await EnsureTeacherOwnsAsync(current.Id, submission.Assignment, ct);

        // Rule 7: marks must fall within [0, MaxMarks].
        if (request.Marks < 0 || request.Marks > submission.Assignment.MaxMarks)
            throw new BusinessRuleException($"Marks must be between 0 and {submission.Assignment.MaxMarks}.");

        submission.Marks = request.Marks;
        submission.Feedback = string.IsNullOrWhiteSpace(request.Feedback) ? null : request.Feedback.Trim();
        submission.Status = SubmissionStatus.Graded;
        submission.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await LoadDtoAsync(submission.Id, ct);
    }

    public async Task<SubmissionDto> UpdateStatusAsync(CurrentUser current, Guid submissionId, UpdateSubmissionStatusRequest request, CancellationToken ct = default)
    {
        var submission = await _db.Submissions
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.Id == submissionId, ct)
            ?? throw NotFoundException.For("Submission", submissionId);

        await EnsureTeacherOwnsAsync(current.Id, submission.Assignment, ct);

        if (!Enum.TryParse<SubmissionStatus>(request.Status, true, out var status))
            throw new BusinessRuleException($"'{request.Status}' is not a valid submission status.");

        if (status == SubmissionStatus.ReturnedForResubmission)
            submission.Marks = null; // a returned submission is no longer considered graded

        submission.Status = status;
        submission.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await LoadDtoAsync(submission.Id, ct);
    }

    private Task<bool> TeacherTeachesAsync(Guid teacherId, Guid classId, Guid subjectId, CancellationToken ct) =>
        _db.TeacherAssignments.AnyAsync(
            t => t.TeacherId == teacherId && t.ClassId == classId && t.SubjectId == subjectId, ct);

    private async Task EnsureTeacherOwnsAsync(Guid teacherId, Assignment assignment, CancellationToken ct)
    {
        if (!await TeacherTeachesAsync(teacherId, assignment.ClassId, assignment.SubjectId, ct))
            throw new ForbiddenException("You are not allocated to teach this subject for this class.");
    }

    private async Task<SubmissionDto> LoadDtoAsync(Guid id, CancellationToken ct)
    {
        var s = await _db.Submissions
            .Include(x => x.Assignment).Include(x => x.Student)
            .FirstAsync(x => x.Id == id, ct);
        return Map(s);
    }

    private static PagedResult<SubmissionDto> Paged(List<Submission> rows, PageQuery query, int total) => new()
    {
        Items = rows.Select(Map).ToList(),
        Page = query.Page,
        PageSize = query.PageSize,
        TotalCount = total
    };

    private static SubmissionDto Map(Submission s) => new(
        s.Id, s.AssignmentId, s.Assignment.Title, s.StudentId, s.Student.FullName,
        s.AnswerText, s.FileUrl, s.SubmittedAt, s.IsLate, s.Status.ToString(),
        s.Marks, s.Assignment.MaxMarks, s.Feedback);
}
