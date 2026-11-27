namespace FixItHub.Domain.Entities;

/// <summary>
/// Server-side refresh token record.
/// Only the hash of the opaque token string is stored — never the raw token.
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    /// <summary>SHA-256 hash of the opaque refresh token.</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAtUtc { get; set; }

    /// <summary>FK to the replacement token (rotation chain tracking).</summary>
    public int? ReplacementTokenId { get; set; }

    // Navigation
    public ApplicationUser User { get; set; } = null!;
    public RefreshToken? ReplacementToken { get; set; }

    public bool IsActive => RevokedAtUtc == null && DateTime.UtcNow < ExpiresAtUtc;
}
