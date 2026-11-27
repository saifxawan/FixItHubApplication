namespace FixItHub.Domain.Entities;

/// <summary>
/// A note or progress record posted by the assigned Technician during InProgress work.
/// </summary>
public class WorkUpdate
{
    public int Id { get; set; }

    public Guid RequestId { get; set; }

    /// <summary>FK to ApplicationUser (Technician who authored this update).</summary>
    public string AuthorId { get; set; } = string.Empty;

    public string Note { get; set; } = string.Empty;

    /// <summary>Time spent in minutes; must be >= 0.</summary>
    public int MinutesSpent { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // Navigation
    public MaintenanceRequest Request { get; set; } = null!;
    public ApplicationUser Author { get; set; } = null!;
}
