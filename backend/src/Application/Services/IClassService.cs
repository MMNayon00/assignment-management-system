using Application.Common;
using Application.Dtos.Classes;

namespace Application.Services;

public interface IClassService
{
    Task<PagedResult<ClassDto>> ListAsync(PageQuery query, CancellationToken ct = default);
    Task<ClassDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<ClassDto> CreateAsync(CreateClassRequest request, CancellationToken ct = default);
    Task<ClassDto> UpdateAsync(Guid id, UpdateClassRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
