namespace Infrastructure.Security;

/// <summary>
/// Strongly typed view of the "Jwt" section in appsettings.json, so token settings
/// are validated and discoverable rather than fetched by magic string.
/// </summary>
public sealed class JwtOptions
{
    // Name of the configuration section these values are bound from.
    public const string SectionName = "Jwt";

    // Who issued the token and who it is meant for. Both are checked on every request.
    public string Issuer { get; set; } = null!;
    public string Audience { get; set; } = null!;
    // The HMAC signing secret. Anyone holding it can forge tokens, so it comes from
    // environment configuration and never from source control.
    public string Key { get; set; } = null!;
    // Token lifetime. Short enough to limit damage from a leak, long enough for a work session.
    public int ExpiryMinutes { get; set; } = 120;
}
