namespace FixItHub.Domain.Entities;

/// <summary>
/// Server-side idempotency record. Prevents duplicate processing of offline sync operations.
/// Each successfully processed OperationId is stored here with a unique index.
/// </summary>
public class ProcessedOperation
{
    public int Id { get; set; }

    /// <summary>Client-generated GUID identifying the idempotent operation.</summary>
    public Guid OperationId { get; set; }

    public string OwnerUserId { get; set; } = string.Empty;

    /// <summary>e.g. "CreateRequest", "AddWorkUpdate"</summary>
    public string OperationType { get; set; } = string.Empty;

    /// <summary>JSON payload reference or result summary stored for replay responses.</summary>
    public string ResultPayload { get; set; } = string.Empty;

    public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
}
