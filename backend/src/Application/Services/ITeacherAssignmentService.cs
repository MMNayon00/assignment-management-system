using Application.Common;
using Application.Dtos.TeacherAssignments;

namespace Application.Services;

/// <summary>
/// Manages teaching allocations — the rows that decide which subject/class pairs a
/// teacher is allowed to work with. AssignmentService and SubmissionService both
/// consult these rows before letting a teacher act.
/// </summary>
public interface ITeacherAssignmentService
{
    /// <summary>
    /// Paged list of allocations. Admins call it unfiltered; a teacher calls it with
    /// their own id to discover what they may teach.
    /// </summary>
    Task<PagedResult<TeacherAssignmentDto>> ListAsync(PageQuery query, Guid? teacherId, CancellationToken ct = default);
    /// <summary>One allocation by id.</summary>
    Task<TeacherAssignmentDto> GetAsync(Guid id, CancellationToken ct = default);
    /// <summary>Grants a teacher access to a subject/class pair. Admin-only.</summary>
    Task<TeacherAssignmentDto> CreateAsync(CreateTeacherAssignmentRequest request, CancellationToken ct = default);
    /// <summary>
    /// Revokes an allocation. Assignments the teacher already created are left alone;
    /// they simply lose the ability to create or grade more.
    /// </summary>
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
