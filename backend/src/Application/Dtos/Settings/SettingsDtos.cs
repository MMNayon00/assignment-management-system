// DTOs for the system settings screen. Strongly typed here (a real bool), even
// though AppSetting stores everything as text - SettingsService does the conversion.
namespace Application.Dtos.Settings;

public sealed record AppSettingsDto(bool AllowSubmissionEditBeforeDeadline);

public sealed record UpdateAppSettingsRequest(bool AllowSubmissionEditBeforeDeadline);
