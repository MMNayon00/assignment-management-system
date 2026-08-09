using Application.Common;
using Application.Dtos.Submissions;

namespace Application.Services;

/// <summary>
/// The submission side of the workflow, covering both actors:
///   student  -> SubmitAsync, UpdateAsync, ListMineAsync
///   teacher  -> ListForAssignmentAsync, GradeAsync, UpdateStatusAsync
/// </summary>
public interface ISubmissionService
{
    /// <summary>Hands in an answer. One per student per assignment; late ones are accepted but flagged.</summary>
    Task<SubmissionDto> SubmitAsync(CurrentUser current, Guid assignmentId, CreateSubmissionRequest request, CancellationToken ct = default);
    /// <summary>
    /// Edits an existing answer. Allowed either because the teacher returned it for
    /// resubmission, or because the admin toggle is on and the deadline has not passed.
    /// </summary>
    Task<SubmissionDto> UpdateAsync(CurrentUser current, Guid submissionId, UpdateSubmissionRequest request, CancellationToken ct = default);
    /// <summary>Teacher/admin view: everyone's submissions for one assignment, for grading.</summary>
    Task<PagedResult<SubmissionDto>> ListForAssignmentAsync(CurrentUser current, Guid assignmentId, PageQuery query, CancellationToken ct = default);
    /// <summary>Student view: my own submissions and results across all assignments.</summary>
    Task<PagedResult<SubmissionDto>> ListMineAsync(CurrentUser current, PageQuery query, CancellationToken ct = default);
    /// <summary>Awards marks (bounded by the assignment's MaxMarks) and optional feedback.</summary>
    Task<SubmissionDto> GradeAsync(CurrentUser current, Guid submissionId, GradeSubmissionRequest request, CancellationToken ct = default);
    /// <summary>Moves a submission through the workflow, e.g. sending it back for rework.</summary>
    Task<SubmissionDto> UpdateStatusAsync(CurrentUser current, Guid submissionId, UpdateSubmissionStatusRequest request, CancellationToken ct = default);
}
