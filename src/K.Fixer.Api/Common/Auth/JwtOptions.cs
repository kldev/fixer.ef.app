using System.ComponentModel.DataAnnotations;

namespace K.Fixer.Api.Common.Auth;

/// <summary>Access token settings. <see cref="Key"/> is a secret: environment variable Jwt__Key, never appsettings.json.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = "KFixer";

    [Required]
    public string Audience { get; init; } = "KFixer";

    /// <summary>HMAC-SHA256 signing key; at least 32 characters.</summary>
    [Required, MinLength(32)]
    public required string Key { get; init; }

    [Range(typeof(TimeSpan), "00:05:00", "1.00:00:00")]
    public TimeSpan TokenLifetime { get; init; } = TimeSpan.FromHours(6);
}
