using Application.Common;
using Application.Dtos.Assignments;
using Application.Dtos.Submissions;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
public sealed class AssignmentsController : ApiControllerBase
{
    private readonly IAssignmentService _assignments;
    private readonly ISubmissionService _submissions;

    public AssignmentsController(IAssignmentService assignments, ISubmissionService submissions)
    {
        _assignments = assignments;
        _submissions = submissions;
    }

    // --- Teacher / Admin views ---

    [HttpGet]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<ActionResult<PagedResult<AssignmentDto>>> List([FromQuery] AssignmentListQuery query, CancellationToken ct)
        => Ok(await _assignments.ListAsync(CurrentUser, query, ct));

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<ActionResult<AssignmentDto>> Get(Guid id, CancellationToken ct)
        => Ok(await _assignments.GetAsync(CurrentUser, id, ct));

    [HttpPost]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult<AssignmentDto>> Create(CreateAssignmentRequest request, CancellationToken ct)
    {
        var created = await _assignments.CreateAsync(CurrentUser, request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult<AssignmentDto>> Update(Guid id, UpdateAssignmentRequest request, CancellationToken ct)
        => Ok(await _assignments.UpdateAsync(CurrentUser, id, request, ct));

    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult<AssignmentDto>> Publish(Guid id, CancellationToken ct)
        => Ok(await _assignments.PublishAsync(CurrentUser, id, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Teacher")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _assignments.DeleteAsync(CurrentUser, id, ct);
        return NoContent();
    }

    // --- Student views (published, own class only) ---

    [HttpGet("available")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<PagedResult<StudentAssignmentDto>>> Available([FromQuery] AssignmentListQuery query, CancellationToken ct)
        => Ok(await _assignments.ListForStudentAsync(CurrentUser, query, ct));

    [HttpGet("available/{id:guid}")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<StudentAssignmentDto>> AvailableDetail(Guid id, CancellationToken ct)
        => Ok(await _assignments.GetForStudentAsync(CurrentUser, id, ct));

    // --- Submissions scoped to an assignment ---

    [HttpPost("{id:guid}/submissions")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<SubmissionDto>> Submit(Guid id, CreateSubmissionRequest request, CancellationToken ct)
    {
        var created = await _submissions.SubmitAsync(CurrentUser, id, request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("{id:guid}/submissions")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<ActionResult<PagedResult<SubmissionDto>>> Submissions(Guid id, [FromQuery] PageQuery query, CancellationToken ct)
        => Ok(await _submissions.ListForAssignmentAsync(CurrentUser, id, query, ct));
}
