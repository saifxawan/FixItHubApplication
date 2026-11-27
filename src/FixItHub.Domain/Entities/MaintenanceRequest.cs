using FixItHub.Domain.Enums;

namespace FixItHub.Domain.Entities;

/// <summary>
/// A maintenance request raised by a Resident.
/// Status lifecycle: Submitted → Assigned → InProgress → Completed | Cancelled
/// </summary>
public class MaintenanceRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>FK to ApplicationUser (Resident).</summary>
    public string ResidentId { get; set; } = string.Empty;

    /// <summary>FK to TechnicianProfile — set when assigned.</summary>
    public int? TechnicianProfileId { get; set; }

    public int CategoryId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;

    public RequestPriority Priority { get; set; } = RequestPriority.Normal;
    public RequestStatus Status { get; set; } = RequestStatus.Submitted;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAtUtc { get; set; }
    public string? CompletionSummary { get; set; }

    // Navigation
    public ApplicationUser Resident { get; set; } = null!;
    public TechnicianProfile? AssignedTechnician { get; set; }
    public ServiceCategory Category { get; set; } = null!;
    public ICollection<WorkUpdate> WorkUpdates { get; set; } = [];
}
