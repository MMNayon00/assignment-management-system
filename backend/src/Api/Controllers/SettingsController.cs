using Application.Dtos.Settings;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>
/// The admin-only system settings screen. The class-level role attribute covers
/// both actions, so neither needs its own.
/// </summary>
[Authorize(Roles = "Admin")]
public sealed class SettingsController : ApiControllerBase
{
    private readonly ISettingsService _settings;

    public SettingsController(ISettingsService settings)
    {
        _settings = settings;
    }

    /// <summary>GET /api/settings — current toggle values.</summary>
    [HttpGet]
    public async Task<ActionResult<AppSettingsDto>> Get(CancellationToken ct)
        => Ok(await _settings.GetAsync(ct));

    /// <summary>PUT /api/settings — saves new toggle values.</summary>
    [HttpPut]
    public async Task<ActionResult<AppSettingsDto>> Update(UpdateAppSettingsRequest request, CancellationToken ct)
        => Ok(await _settings.UpdateAsync(request, ct));
}
