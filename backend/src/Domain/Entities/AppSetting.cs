namespace Domain.Entities;

/// <summary>
/// A single configuration row in a generic key/value table. Using one flexible table
/// means adding a new toggle needs no migration — just a new key. The trade-off is
/// that everything is stored as text and must be parsed on read (see SettingsService).
/// </summary>
public class AppSetting
{
    public Guid Id { get; set; }

    /// <summary>Setting name. Uniquely indexed; use the constants in <see cref="AppSettingKeys"/>.</summary>
    public string Key { get; set; } = null!;

    /// <summary>Value as text, e.g. "true"/"false" for boolean toggles.</summary>
    public string Value { get; set; } = null!;

    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// The known setting keys, kept as constants so writers and readers can never
/// disagree over a typo'd string literal.
/// </summary>
public static class AppSettingKeys
{
    /// <summary>
    /// When "true", students may edit an already-submitted answer as long as the
    /// deadline has not passed. Enforced in SubmissionService.UpdateAsync.
    /// </summary>
    public const string AllowSubmissionEditBeforeDeadline = "AllowSubmissionEditBeforeDeadline";
}
