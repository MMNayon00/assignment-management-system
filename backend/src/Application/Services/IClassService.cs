using Application.Common;
using Application.Dtos.Classes;

namespace Application.Services;

/// <summary>
/// Admin CRUD over classes. A class is the root of the data hierarchy, so creating
/// one is normally the first thing an admin does in a fresh system.
/// </summary>
public interface IClassService
{
    /// <summary>Paged list, searchable by name or code.</summary>
    Task<PagedResult<ClassDto>> ListAsync(PageQuery query, CancellationToken ct = default);
    /// <summary>One class, with its subject and student counts.</summary>
    Task<ClassDto> GetAsync(Guid id, CancellationToken ct = default);
    /// <summary>Creates a class. The code must be unique across the system.</summary>
    Task<ClassDto> CreateAsync(CreateClassRequest request, CancellationToken ct = default);
    /// <summary>Renames a class or changes its code.</summary>
    Task<ClassDto> UpdateAsync(Guid id, UpdateClassRequest request, CancellationToken ct = default);
    /// <summary>
    /// Deletes a class, but only if nothing depends on it — a class that still has
    /// subjects or students is refused rather than cascade-deleted.
    /// </summary>
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
