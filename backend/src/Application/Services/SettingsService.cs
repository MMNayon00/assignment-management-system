using Application.Abstractions;
using Application.Dtos.Settings;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

/// <summary>
/// Turns the generic text-based AppSettings rows into a strongly typed settings
/// object, and back again. All the string parsing lives here so no other service
/// has to know that "true" is stored as text.
/// </summary>
public sealed class SettingsService : ISettingsService
{
    private readonly IAppDbContext _db;

    public SettingsService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<AppSettingsDto> GetAsync(CancellationToken ct = default)
    {
        var allowEdit = await IsSubmissionEditAllowedAsync(ct);
        return new AppSettingsDto(allowEdit);
    }

    /// <summary>
    /// Upsert: update the row if the key already exists, otherwise insert it. The
    /// settings table starts out empty, so the insert branch is the normal first write.
    /// </summary>
    public async Task<AppSettingsDto> UpdateAsync(UpdateAppSettingsRequest request, CancellationToken ct = default)
    {
        var setting = await _db.AppSettings
            .FirstOrDefaultAsync(s => s.Key == AppSettingKeys.AllowSubmissionEditBeforeDeadline, ct);

        if (setting is null)
        {
            // First time this key is written — create the row and let EF track it as new.
            setting = new AppSetting { Id = Guid.NewGuid(), Key = AppSettingKeys.AllowSubmissionEditBeforeDeadline };
            _db.AppSettings.Add(setting);
        }

        // bool -> text, because the column stores strings.
        setting.Value = request.AllowSubmissionEditBeforeDeadline ? "true" : "false";
        setting.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return new AppSettingsDto(request.AllowSubmissionEditBeforeDeadline);
    }

    /// <summary>
    /// Text -> bool. Case-insensitive so a value hand-edited as "True" still works.
    /// </summary>
    public async Task<bool> IsSubmissionEditAllowedAsync(CancellationToken ct = default)
    {
        var setting = await _db.AppSettings
            .FirstOrDefaultAsync(s => s.Key == AppSettingKeys.AllowSubmissionEditBeforeDeadline, ct);

        // Default to allowing edits when the flag has never been set.
        return setting is null || setting.Value.Equals("true", StringComparison.OrdinalIgnoreCase);
    }
}
