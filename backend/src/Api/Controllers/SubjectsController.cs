using Application.Common;
using Application.Dtos.Subjects;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>
/// Admin CRUD for subjects at /api/subjects. Same REST shape as ClassesController,
/// plus an optional ?classId= filter on the list.
/// </summary>
[Authorize(Roles = "Admin")]
public sealed class SubjectsController : ApiControllerBase
{
    private readonly ISubjectService _subjects;

    public SubjectsController(ISubjectService subjects)
    {
        _subjects = subjects;
    }

    /// <summary>GET /api/subjects?classId= — paged list, optionally limited to one class.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<SubjectDto>>> List([FromQuery] PageQuery query, [FromQuery] Guid? classId, CancellationToken ct)
        => Ok(await _subjects.ListAsync(query, classId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SubjectDto>> Get(Guid id, CancellationToken ct)
        => Ok(await _subjects.GetAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<SubjectDto>> Create(CreateSubjectRequest request, CancellationToken ct)
    {
        var created = await _subjects.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<SubjectDto>> Update(Guid id, UpdateSubjectRequest request, CancellationToken ct)
        => Ok(await _subjects.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _subjects.DeleteAsync(id, ct);
        return NoContent();
    }
}
