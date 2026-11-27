namespace FixItHub.Domain.Enums;

/// <summary>Synchronization state for client-side queued operations.</summary>
public enum SyncStatus
{
    Pending = 0,
    Syncing = 1,
    Synced = 2,
    Failed = 3,
    Conflict = 4
}
