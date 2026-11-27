namespace FixItHub.Domain.Entities;

/// <summary>Additional profile data for Technician-role users.</summary>
public class TechnicianProfile
{
    public int Id { get; set; }

    /// <summary>FK to ApplicationUser.</summary>
    public string ApplicationUserId { get; set; } = string.Empty;

    /// <summary>Whether the technician is currently accepting assignments.</summary>
    public bool IsAvailable { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    // Navigation
    public ApplicationUser User { get; set; } = null!;
    public ICollection<TechnicianCategory> TechnicianCategories { get; set; } = [];
    public ICollection<MaintenanceRequest> AssignedRequests { get; set; } = [];
}
