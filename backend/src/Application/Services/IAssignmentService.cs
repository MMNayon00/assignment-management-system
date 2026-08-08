using Application.Common;
using Application.Dtos.Assignments;

namespace Application.Services;

public interface IAssignmentService
{
    Task<PagedResult<AssignmentDto>> ListAsync(CurrentUser current, AssignmentListQuery query, CancellationToken ct = default);
    Task<AssignmentDto> GetAsync(CurrentUser current, Guid id, CancellationToken ct = default);

    Task<PagedResult<StudentAssignmentDto>> ListForStudentAsync(CurrentUser current, AssignmentListQuery query, CancellationToken ct = default);
    Task<StudentAssignmentDto> GetForStudentAsync(CurrentUser current, Guid id, CancellationToken ct = default);

    Task<AssignmentDto> CreateAsync(CurrentUser current, CreateAssignmentRequest request, CancellationToken ct = default);
    Task<AssignmentDto> UpdateAsync(CurrentUser current, Guid id, UpdateAssignmentRequest request, CancellationToken ct = default);
    Task<AssignmentDto> PublishAsync(CurrentUser current, Guid id, CancellationToken ct = default);
    Task DeleteAsync(CurrentUser current, Guid id, CancellationToken ct = default);
}
