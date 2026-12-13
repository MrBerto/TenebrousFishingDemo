using System.ComponentModel.DataAnnotations;

namespace TenebrousLands.Management.Api.Admin;

/// <summary>The single admin account. Set from environment variables or a secret store, never from the repo.</summary>
public sealed class AdminAccountSettings
{
    public const string Section = "Admin";

    [Required]
    public string Username { get; set; } = string.Empty;

    /// <summary>Made by <c>dotnet run --project src/TenebrousLands.Management.Api -- hash-password</c>.</summary>
    [Required]
    public string PasswordHash { get; set; } = string.Empty;
}

public sealed class AdminTokenSettings
{
    public const string Section = "Jwt";

    /// <summary>At least 32 random bytes, base64. The tokens are only as secret as this key.</summary>
    [Required, MinLength(44)]
    public string SigningKey { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = "TenebrousLandsManagement";

    [Range(1, 24)]
    public int LifetimeHours { get; set; } = 8;
}
