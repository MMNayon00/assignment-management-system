using Application.Common;
using Application.Dtos.Submissions;

namespace Application.Services;

public interface ISubmissionService
{
    Task<SubmissionDto> SubmitAsync(CurrentUser current, Guid assignmentId, CreateSubmissionRequest request, CancellationToken ct = default);
    Task<SubmissionDto> UpdateAsync(CurrentUser current, Guid submissionId, UpdateSubmissionRequest request, CancellationToken ct = default);
    Task<PagedResult<SubmissionDto>> ListForAssignmentAsync(CurrentUser current, Guid assignmentId, PageQuery query, CancellationToken ct = default);
    Task<PagedResult<SubmissionDto>> ListMineAsync(CurrentUser current, PageQuery query, CancellationToken ct = default);
    Task<SubmissionDto> GradeAsync(CurrentUser current, Guid submissionId, GradeSubmissionRequest request, CancellationToken ct = default);
    Task<SubmissionDto> UpdateStatusAsync(CurrentUser current, Guid submissionId, UpdateSubmissionStatusRequest request, CancellationToken ct = default);
}
