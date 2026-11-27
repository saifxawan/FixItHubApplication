using FixItHub.Contracts.Sync;

namespace FixItHub.Application.Interfaces;

/// <summary>ISP: Sync queue concerns isolated from other services.</summary>
public interface ISyncService
{
    Task<SyncBatchResponse> ProcessOperationsAsync(SyncBatchRequest request, string userId, CancellationToken ct = default);
}
