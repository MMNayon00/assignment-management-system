using Application.Common;
using Application.Dtos.Users;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>
/// Admin user administration at /api/users. The role requirement is declared once
/// at class level and inherited by every action below.
/// </summary>
[Authorize(Roles = "Admin")]
public sealed class UsersController : ApiControllerBase
{
    private readonly IUserService _users;

    public UsersController(IUserService users)
    {
        _users = users;
    }

    /// <summary>GET /api/users?page=&amp;role= — paged, searchable, optionally filtered by role.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<UserDto>>> List([FromQuery] PageQuery query, [FromQuery] string? role, CancellationToken ct)
        => Ok(await _users.ListAsync(query, role, ct));

    /// <summary>
    /// GET /api/users/{id} — one user. The :guid route constraint means a non-GUID id
    /// never reaches the action; it simply fails to match the route (404).
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserDto>> Get(Guid id, CancellationToken ct)
        => Ok(await _users.GetAsync(id, ct));

    /// <summary>
    /// POST /api/users — creates a user and returns 201 with a Location header pointing
    /// at the new resource, which is what CreatedAtAction builds from the Get action.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request, CancellationToken ct)
    {
        var created = await _users.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>PUT /api/users/{id} — updates name, role and class.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserDto>> Update(Guid id, UpdateUserRequest request, CancellationToken ct)
        => Ok(await _users.UpdateAsync(id, request, ct));

    /// <summary>
    /// POST /api/users/{id}/activate and /deactivate — two explicit endpoints rather
    /// than one taking a boolean, so the intent is visible in the request itself.
    /// </summary>
    [HttpPost("{id:guid}/activate")]
    public async Task<ActionResult<UserDto>> Activate(Guid id, CancellationToken ct)
        => Ok(await _users.SetActiveAsync(id, true, ct));

    [HttpPost("{id:guid}/deactivate")]
    public async Task<ActionResult<UserDto>> Deactivate(Guid id, CancellationToken ct)
        => Ok(await _users.SetActiveAsync(id, false, ct));
}
