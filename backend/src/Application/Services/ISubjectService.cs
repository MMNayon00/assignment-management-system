using Application.Common;
using Application.Dtos.Subjects;

namespace Application.Services;

/// <summary>
/// Admin CRUD over subjects. Remember a subject lives inside one class, so most
/// operations take or filter by a ClassId.
/// </summary>
public interface ISubjectService
{
    /// <summary>Paged list, optionally narrowed to a single class.</summary>
    Task<PagedResult<SubjectDto>> ListAsync(PageQuery query, Guid? classId, CancellationToken ct = default);
    /// <summary>One subject, with its class name resolved.</summary>
    Task<SubjectDto> GetAsync(Guid id, CancellationToken ct = default);
    /// <summary>Creates a subject in a class. The code must be unique within that class.</summary>
    Task<SubjectDto> CreateAsync(CreateSubjectRequest request, CancellationToken ct = default);
    /// <summary>Edits a subject, including moving it to a different class.</summary>
    Task<SubjectDto> UpdateAsync(Guid id, UpdateSubjectRequest request, CancellationToken ct = default);
    /// <summary>
    /// Deletes a subject, refusing if any assignment or teacher allocation still
    /// points at it.
    /// </summary>
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
