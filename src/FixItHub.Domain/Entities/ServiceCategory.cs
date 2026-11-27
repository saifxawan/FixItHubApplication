namespace FixItHub.Domain.Entities;

/// <summary>
/// A service category (e.g. Plumbing, Electrical, HVAC).
/// Names must be case-insensitively unique.
/// </summary>
public class ServiceCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Normalized (upper-case) name used for uniqueness checks.</summary>
    public string NormalizedName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    // Navigation
    public ICollection<TechnicianCategory> TechnicianCategories { get; set; } = [];
    public ICollection<MaintenanceRequest> Requests { get; set; } = [];
}
