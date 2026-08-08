using Application.Dtos.Settings;

namespace Application.Services;

public interface ISettingsService
{
    Task<AppSettingsDto> GetAsync(CancellationToken ct = default);
    Task<AppSettingsDto> UpdateAsync(UpdateAppSettingsRequest request, CancellationToken ct = default);
    Task<bool> IsSubmissionEditAllowedAsync(CancellationToken ct = default);
}
