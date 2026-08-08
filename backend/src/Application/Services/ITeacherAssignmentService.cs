using Application.Common;
using Application.Dtos.TeacherAssignments;

namespace Application.Services;

public interface ITeacherAssignmentService
{
    Task<PagedResult<TeacherAssignmentDto>> ListAsync(PageQuery query, Guid? teacherId, CancellationToken ct = default);
    Task<TeacherAssignmentDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<TeacherAssignmentDto> CreateAsync(CreateTeacherAssignmentRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
