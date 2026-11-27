using System.ComponentModel.DataAnnotations;
using FixItHub.Domain.Enums;

namespace FixItHub.Presentation.Client.Models;

/// <summary>Client-side cached request summary partitioned by OwnerUserId.</summary>
public class CachedRequestSummary
{
    [Key]
    public string CacheKey { get; set; } = string.Empty;
    public Guid RequestId { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string ResidentDisplayName { get; set; } = string.Empty;
    public string? TechnicianDisplayName { get; set; }
    public RequestPriority Priority { get; set; }
    public RequestStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public bool IsLocalDraft { get; set; }
}

/// <summary>Client-side cached request detail JSON partitioned by OwnerUserId.</summary>
public class CachedRequestDetail
{
    [Key]
    public string CacheKey { get; set; } = string.Empty;
    public Guid RequestId { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public string DetailJson { get; set; } = string.Empty;
    public DateTime CachedAtUtc { get; set; }
}

/// <summary>Client-side cached service category.</summary>
public class CachedCategory
{
    [Key]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int RequestCount { get; set; }
}

/// <summary>Durable offline synchronization queue item partitioned by OwnerUserId.</summary>
public class SyncQueueItem
{
    [Key]
    public Guid OperationId { get; set; } = Guid.NewGuid();
    public string OwnerUserId { get; set; } = string.Empty;
    public OperationType OperationType { get; set; }
    public string Payload { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public int RetryCount { get; set; }
    public SyncStatus SyncStatus { get; set; } = SyncStatus.Pending;
    public string? LastError { get; set; }
}

/// <summary>Per-user synchronization metadata.</summary>
public class LocalSyncMetadata
{
    [Key]
    public string OwnerUserId { get; set; } = string.Empty;
    public DateTime? LastSynchronizedAtUtc { get; set; }
}

