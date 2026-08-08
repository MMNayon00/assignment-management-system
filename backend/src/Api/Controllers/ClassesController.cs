using Application.Common;
using Application.Dtos.Classes;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize(Roles = "Admin")]
public sealed class ClassesController : ApiControllerBase
{
    private readonly IClassService _classes;

    public ClassesController(IClassService classes)
    {
        _classes = classes;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ClassDto>>> List([FromQuery] PageQuery query, CancellationToken ct)
        => Ok(await _classes.ListAsync(query, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ClassDto>> Get(Guid id, CancellationToken ct)
        => Ok(await _classes.GetAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<ClassDto>> Create(CreateClassRequest request, CancellationToken ct)
    {
        var created = await _classes.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ClassDto>> Update(Guid id, UpdateClassRequest request, CancellationToken ct)
        => Ok(await _classes.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _classes.DeleteAsync(id, ct);
        return NoContent();
    }
}
