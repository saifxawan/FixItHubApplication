namespace FixItHub.Domain.Entities;

/// <summary>
/// Explicit many-to-many join entity linking technicians to their skill categories.
/// Composite primary key (TechnicianProfileId, ServiceCategoryId) is unique.
/// </summary>
public class TechnicianCategory
{
    public int TechnicianProfileId { get; set; }
    public int ServiceCategoryId { get; set; }
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;

    // Navigation
    public TechnicianProfile TechnicianProfile { get; set; } = null!;
    public ServiceCategory ServiceCategory { get; set; } = null!;
}
