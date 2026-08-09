// DTOs for student submissions and teacher grading.
//
// The request types split the workflow by who performs each step: students use
// Create/Update, teachers use Grade and UpdateStatus.
namespace Application.Dtos.Submissions;

public sealed record SubmissionDto(
    Guid Id,
    Guid AssignmentId,
    string AssignmentTitle,
    Guid StudentId,
    string StudentName,
    string AnswerText,
    string? FileUrl,
    DateTime SubmittedAt,
    bool IsLate,
    string Status,
    int? Marks,
    int MaxMarks,
    string? Feedback);

public sealed record CreateSubmissionRequest(string AnswerText, string? FileUrl);

public sealed record UpdateSubmissionRequest(string AnswerText, string? FileUrl);

public sealed record GradeSubmissionRequest(int Marks, string? Feedback);

public sealed record UpdateSubmissionStatusRequest(string Status);
