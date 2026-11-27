using Microsoft.AspNetCore.Identity;

namespace FixItHub.Domain.Entities;

/// <summary>
/// Extended application user. Inherits ASP.NET Core Identity infrastructure.
/// Role membership is managed through Identity role tables.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>Friendly display name shown throughout the application.</summary>
    public string DisplayName { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    // Navigation
    public TechnicianProfile? TechnicianProfile { get; set; }
    public ICollection<MaintenanceRequest> ResidentRequests { get; set; } = [];
    public ICollection<WorkUpdate> WorkUpdates { get; set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
}
