using Application.Common;
using Application.Dtos.Submissions;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>
/// Submissions at /api/submissions — operations on a submission that already exists.
/// (Creating one lives on AssignmentsController, nested under its assignment.)
///
/// The role split is the whole story here: students read and edit their own work,
/// teachers grade it and move it through the workflow.
/// </summary>
[Authorize]
public sealed class SubmissionsController : ApiControllerBase
{
    private readonly ISubmissionService _submissions;

    public SubmissionsController(ISubmissionService submissions)
    {
        _submissions = submissions;
    }

    /// <summary>
    /// GET /api/submissions/mine — the student's results page. "mine" is resolved from
    /// the token, so no id is accepted and no student can ask for another's work.
    /// </summary>
    [HttpGet("mine")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<PagedResult<SubmissionDto>>> Mine([FromQuery] PageQuery query, CancellationToken ct)
        => Ok(await _submissions.ListMineAsync(CurrentUser, query, ct));

    /// <summary>
    /// PUT /api/submissions/{id} — a student revises their answer. Whether that is
    /// currently allowed is decided by the service (returned-for-rework, or the admin
    /// toggle plus an unexpired deadline).
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<SubmissionDto>> Update(Guid id, UpdateSubmissionRequest request, CancellationToken ct)
        => Ok(await _submissions.UpdateAsync(CurrentUser, id, request, ct));

    /// <summary>
    /// PATCH /api/submissions/{id}/grade — awards marks and feedback.
    /// PATCH rather than PUT because it changes a few fields, not the whole resource.
    /// </summary>
    [HttpPatch("{id:guid}/grade")]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult<SubmissionDto>> Grade(Guid id, GradeSubmissionRequest request, CancellationToken ct)
        => Ok(await _submissions.GradeAsync(CurrentUser, id, request, ct));

    /// <summary>
    /// PATCH /api/submissions/{id}/status — moves the submission through the workflow,
    /// in practice sending it back to the student for resubmission.
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult<SubmissionDto>> UpdateStatus(Guid id, UpdateSubmissionStatusRequest request, CancellationToken ct)
        => Ok(await _submissions.UpdateStatusAsync(CurrentUser, id, request, ct));
}
