namespace Domain.Entities;

public class AppSetting
{
    public Guid Id { get; set; }
    public string Key { get; set; } = null!;
    public string Value { get; set; } = null!;

    public DateTime UpdatedAt { get; set; }
}

public static class AppSettingKeys
{
    public const string AllowSubmissionEditBeforeDeadline = "AllowSubmissionEditBeforeDeadline";
}
