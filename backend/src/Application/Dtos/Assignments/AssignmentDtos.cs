// DTOs for assignments. Note the two different read shapes: staff get the full
// AssignmentDto, students get the trimmed StudentAssignmentDto below.
namespace Application.Dtos.Assignments;

public sealed record AssignmentDto(
    Guid Id,
    string Title,
    string Description,
    DateTime Deadline,
    int MaxMarks,
    string Status,
    Guid ClassId,
    string ClassName,
    Guid SubjectId,
    string SubjectName,
    Guid CreatedByTeacherId,
    string CreatedByTeacherName,
    int SubmissionCount,
    DateTime CreatedAt);

/// <summary>Student-facing projection that folds in the caller's own submission, if any.</summary>
public sealed record StudentAssignmentDto(
    Guid Id,
    string Title,
    string Description,
    DateTime Deadline,
    int MaxMarks,
    string SubjectName,
    string ClassName,
    bool IsPastDeadline,
    bool HasSubmitted,
    string? SubmissionStatus,
    int? Marks);

public sealed record CreateAssignmentRequest(
    string Title,
    string Description,
    DateTime Deadline,
    int MaxMarks,
    Guid ClassId,
    Guid SubjectId);

public sealed record UpdateAssignmentRequest(
    string Title,
    string Description,
    DateTime Deadline,
    int MaxMarks);

public sealed class AssignmentListQuery : Application.Common.PageQuery
{
    public Guid? ClassId { get; set; }
    public Guid? SubjectId { get; set; }
    public string? Status { get; set; }
}
