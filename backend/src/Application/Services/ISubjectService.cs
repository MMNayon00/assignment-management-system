using Application.Common;
using Application.Dtos.Subjects;

namespace Application.Services;

public interface ISubjectService
{
    Task<PagedResult<SubjectDto>> ListAsync(PageQuery query, Guid? classId, CancellationToken ct = default);
    Task<SubjectDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<SubjectDto> CreateAsync(CreateSubjectRequest request, CancellationToken ct = default);
    Task<SubjectDto> UpdateAsync(Guid id, UpdateSubjectRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
