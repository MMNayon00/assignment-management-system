using Application.Common;
using Application.Dtos.Assignments;

namespace Application.Services;

/// <summary>
/// Everything to do with assignments. Note the deliberate split between the
/// staff-facing methods (ListAsync/GetAsync, full detail) and the student-facing
/// ones (ListForStudentAsync/GetForStudentAsync, published-only and trimmed down).
///
/// Every method takes a CurrentUser: authorization is part of the operation, not
/// something the controller is trusted to have done beforehand.
/// </summary>
public interface IAssignmentService
{
    /// <summary>
    /// Staff list. Admins see everything; teachers are silently narrowed to the
    /// class/subject pairs they are allocated to.
    /// </summary>
    Task<PagedResult<AssignmentDto>> ListAsync(CurrentUser current, AssignmentListQuery query, CancellationToken ct = default);
    /// <summary>Staff detail view, including the submission count.</summary>
    Task<AssignmentDto> GetAsync(CurrentUser current, Guid id, CancellationToken ct = default);

    /// <summary>
    /// Student list: published assignments for the caller's own class only, each
    /// annotated with that student's own submission state.
    /// </summary>
    Task<PagedResult<StudentAssignmentDto>> ListForStudentAsync(CurrentUser current, AssignmentListQuery query, CancellationToken ct = default);
    /// <summary>Student detail view. Throws Forbidden for a draft or another class's assignment.</summary>
    Task<StudentAssignmentDto> GetForStudentAsync(CurrentUser current, Guid id, CancellationToken ct = default);

    /// <summary>Creates a draft. Requires an allocation for the chosen class and subject.</summary>
    Task<AssignmentDto> CreateAsync(CurrentUser current, CreateAssignmentRequest request, CancellationToken ct = default);
    /// <summary>Edits title, description, deadline or marks. Class and subject are fixed once created.</summary>
    Task<AssignmentDto> UpdateAsync(CurrentUser current, Guid id, UpdateAssignmentRequest request, CancellationToken ct = default);
    /// <summary>Flips Draft -> Published, making the assignment visible to students.</summary>
    Task<AssignmentDto> PublishAsync(CurrentUser current, Guid id, CancellationToken ct = default);
    /// <summary>Deletes a draft or assignment, but refuses once students have submitted.</summary>
    Task DeleteAsync(CurrentUser current, Guid id, CancellationToken ct = default);
}
