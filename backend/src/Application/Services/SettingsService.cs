using Application.Abstractions;
using Application.Dtos.Settings;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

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

    public async Task<AppSettingsDto> UpdateAsync(UpdateAppSettingsRequest request, CancellationToken ct = default)
    {
        var setting = await _db.AppSettings
            .FirstOrDefaultAsync(s => s.Key == AppSettingKeys.AllowSubmissionEditBeforeDeadline, ct);

        if (setting is null)
        {
            setting = new AppSetting { Id = Guid.NewGuid(), Key = AppSettingKeys.AllowSubmissionEditBeforeDeadline };
            _db.AppSettings.Add(setting);
        }

        setting.Value = request.AllowSubmissionEditBeforeDeadline ? "true" : "false";
        setting.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return new AppSettingsDto(request.AllowSubmissionEditBeforeDeadline);
    }

    public async Task<bool> IsSubmissionEditAllowedAsync(CancellationToken ct = default)
    {
        var setting = await _db.AppSettings
            .FirstOrDefaultAsync(s => s.Key == AppSettingKeys.AllowSubmissionEditBeforeDeadline, ct);

        // Default to allowing edits when the flag has never been set.
        return setting is null || setting.Value.Equals("true", StringComparison.OrdinalIgnoreCase);
    }
}
