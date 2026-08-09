using Application.Common;
using Application.Dtos.Assignments;
using Application.Dtos.Submissions;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>
/// Assignments at /api/assignments — the busiest controller, serving three distinct
/// audiences from one route prefix:
///
///   /api/assignments/...                 teacher and admin management
///   /api/assignments/available/...       the student's read-only view
///   /api/assignments/{id}/submissions    handing in and reading submissions
///
/// The class-level [Authorize] means "must be logged in"; each action then narrows
/// that to the specific roles allowed.
/// </summary>
[Authorize]
public sealed class AssignmentsController : ApiControllerBase
{
    private readonly IAssignmentService _assignments;
    // Two services, because the assignment-scoped submission routes naturally hang off
    // this controller's URL even though the logic belongs to the submission service.
    private readonly ISubmissionService _submissions;

    public AssignmentsController(IAssignmentService assignments, ISubmissionService submissions)
    {
        _assignments = assignments;
        _submissions = submissions;
    }

    // --- Teacher / Admin views ---

    /// <summary>
    /// GET /api/assignments — the management list. Both roles share the endpoint;
    /// the service narrows a teacher's results to their own allocations.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<ActionResult<PagedResult<AssignmentDto>>> List([FromQuery] AssignmentListQuery query, CancellationToken ct)
        => Ok(await _assignments.ListAsync(CurrentUser, query, ct));

    /// <summary>GET /api/assignments/{id} — full detail for staff.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<ActionResult<AssignmentDto>> Get(Guid id, CancellationToken ct)
        => Ok(await _assignments.GetAsync(CurrentUser, id, ct));

    /// <summary>
    /// POST /api/assignments — creates a draft. Teacher only: an admin holds no teaching
    /// allocation, so there is no class/subject they could legitimately create for.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult<AssignmentDto>> Create(CreateAssignmentRequest request, CancellationToken ct)
    {
        var created = await _assignments.CreateAsync(CurrentUser, request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>PUT /api/assignments/{id} — edits the content of an existing assignment.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult<AssignmentDto>> Update(Guid id, UpdateAssignmentRequest request, CancellationToken ct)
        => Ok(await _assignments.UpdateAsync(CurrentUser, id, request, ct));

    /// <summary>
    /// POST /api/assignments/{id}/publish — makes it visible to students.
    ///
    /// Modelled as an action-style sub-resource rather than a PUT of a status field,
    /// because it is a distinct operation with its own permission and its own meaning.
    /// </summary>
    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult<AssignmentDto>> Publish(Guid id, CancellationToken ct)
        => Ok(await _assignments.PublishAsync(CurrentUser, id, ct));

    /// <summary>DELETE /api/assignments/{id} — 204 on success, 409 once submissions exist.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Teacher")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _assignments.DeleteAsync(CurrentUser, id, ct);
        return NoContent();
    }

    // --- Student views (published, own class only) ---

    /// <summary>
    /// GET /api/assignments/available — the student list: published assignments for
    /// their own class, each annotated with their own submission state.
    ///
    /// A separate route from the staff list on purpose. Different audience, different
    /// shape, different rules — keeping them apart means neither can leak into the other.
    /// </summary>
    [HttpGet("available")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<PagedResult<StudentAssignmentDto>>> Available([FromQuery] AssignmentListQuery query, CancellationToken ct)
        => Ok(await _assignments.ListForStudentAsync(CurrentUser, query, ct));

    /// <summary>GET /api/assignments/available/{id} — student detail view.</summary>
    [HttpGet("available/{id:guid}")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<StudentAssignmentDto>> AvailableDetail(Guid id, CancellationToken ct)
        => Ok(await _assignments.GetForStudentAsync(CurrentUser, id, ct));

    // --- Submissions scoped to an assignment ---

    /// <summary>
    /// POST /api/assignments/{id}/submissions — a student hands in an answer.
    ///
    /// Nested under the assignment because a submission has no meaning without one.
    /// Returns a plain 201 rather than CreatedAtAction, since there is no single-item
    /// GET route for a submission to point at.
    /// </summary>
    [HttpPost("{id:guid}/submissions")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<SubmissionDto>> Submit(Guid id, CreateSubmissionRequest request, CancellationToken ct)
    {
        var created = await _submissions.SubmitAsync(CurrentUser, id, request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>
    /// GET /api/assignments/{id}/submissions — the grading list: every student's
    /// submission for this assignment.
    /// </summary>
    [HttpGet("{id:guid}/submissions")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<ActionResult<PagedResult<SubmissionDto>>> Submissions(Guid id, [FromQuery] PageQuery query, CancellationToken ct)
        => Ok(await _submissions.ListForAssignmentAsync(CurrentUser, id, query, ct));
}
