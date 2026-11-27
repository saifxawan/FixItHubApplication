namespace FixItHub.Domain.Enums;

/// <summary>
/// Lifecycle states for a maintenance request.
/// Valid transitions:
///   Submitted → Assigned → InProgress → Completed
///   Submitted → Cancelled
/// Completed and Cancelled are terminal.
/// </summary>
public enum RequestStatus
{
    Submitted = 0,
    Assigned = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}
