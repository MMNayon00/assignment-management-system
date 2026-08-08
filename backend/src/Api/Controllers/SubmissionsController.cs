using Application.Common;
using Application.Dtos.Submissions;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
public sealed class SubmissionsController : ApiControllerBase
{
    private readonly ISubmissionService _submissions;

    public SubmissionsController(ISubmissionService submissions)
    {
        _submissions = submissions;
    }

    [HttpGet("mine")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<PagedResult<SubmissionDto>>> Mine([FromQuery] PageQuery query, CancellationToken ct)
        => Ok(await _submissions.ListMineAsync(CurrentUser, query, ct));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<SubmissionDto>> Update(Guid id, UpdateSubmissionRequest request, CancellationToken ct)
        => Ok(await _submissions.UpdateAsync(CurrentUser, id, request, ct));

    [HttpPatch("{id:guid}/grade")]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult<SubmissionDto>> Grade(Guid id, GradeSubmissionRequest request, CancellationToken ct)
        => Ok(await _submissions.GradeAsync(CurrentUser, id, request, ct));

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult<SubmissionDto>> UpdateStatus(Guid id, UpdateSubmissionStatusRequest request, CancellationToken ct)
        => Ok(await _submissions.UpdateStatusAsync(CurrentUser, id, request, ct));
}
