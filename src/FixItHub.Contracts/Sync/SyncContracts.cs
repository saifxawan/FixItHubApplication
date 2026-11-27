using System.ComponentModel.DataAnnotations;
using FixItHub.Domain.Enums;

namespace FixItHub.Contracts.Sync;

public record SyncOperationRequest(
    [Required] Guid OperationId,
    [Required] OperationType OperationType,
    [Required] string Payload
);

public record SyncOperationResponse(
    Guid OperationId,
    bool IsIdempotentReplay,
    string ResultPayload
);

public record SyncBatchRequest(
    [Required] IEnumerable<SyncOperationRequest> Operations
);

public record SyncBatchResponse(
    IEnumerable<SyncOperationResponse> Results
);
