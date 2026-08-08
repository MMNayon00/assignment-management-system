using Application.Common;
using Application.Dtos.TeacherAssignments;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
[Route("api/teacher-assignments")]
public sealed class TeacherAssignmentsController : ApiControllerBase
{
    private readonly ITeacherAssignmentService _service;

    public TeacherAssignmentsController(ITeacherAssignmentService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PagedResult<TeacherAssignmentDto>>> List([FromQuery] PageQuery query, [FromQuery] Guid? teacherId, CancellationToken ct)
        => Ok(await _service.ListAsync(query, teacherId, ct));

    /// <summary>The signed-in teacher's own allocations, used to drive assignment creation.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult<PagedResult<TeacherAssignmentDto>>> Mine([FromQuery] PageQuery query, CancellationToken ct)
        => Ok(await _service.ListAsync(query, CurrentUser.Id, ct));

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<TeacherAssignmentDto>> Get(Guid id, CancellationToken ct)
        => Ok(await _service.GetAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<TeacherAssignmentDto>> Create(CreateTeacherAssignmentRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
