namespace Application.Dtos.Settings;

public sealed record AppSettingsDto(bool AllowSubmissionEditBeforeDeadline);

public sealed record UpdateAppSettingsRequest(bool AllowSubmissionEditBeforeDeadline);
