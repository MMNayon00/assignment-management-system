using Application.Dtos.Settings;

namespace Application.Services;

/// <summary>
/// Reads and writes the handful of admin-controlled system toggles stored in the
/// AppSettings key/value table.
/// </summary>
public interface ISettingsService
{
    /// <summary>Current settings, for the admin settings screen.</summary>
    Task<AppSettingsDto> GetAsync(CancellationToken ct = default);

    /// <summary>Saves new settings. Admin-only — enforced at the controller.</summary>
    Task<AppSettingsDto> UpdateAsync(UpdateAppSettingsRequest request, CancellationToken ct = default);

    /// <summary>
    /// Convenience read of the single flag SubmissionService needs when deciding
    /// whether a student may edit an answer they already handed in.
    /// </summary>
    Task<bool> IsSubmissionEditAllowedAsync(CancellationToken ct = default);
}
