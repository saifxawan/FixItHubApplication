using System.Text.Json;
using FixItHub.Contracts.Categories;
using FixItHub.Contracts.Requests;
using FixItHub.Contracts.Sync;
using FixItHub.Domain.Enums;
using FixItHub.Presentation.Client.Data;
using FixItHub.Presentation.Client.Models;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.Presentation.Client.Services;

public interface ISyncQueue
{
    Task<int> GetPendingCountAsync(string ownerUserId);
    Task<List<SyncQueueItem>> GetQueueItemsAsync(string ownerUserId);
    Task<DateTime?> GetLastSyncTimeAsync(string ownerUserId);
    Task EnqueueAsync(string ownerUserId, OperationType opType, object payload);
    Task RetryItemAsync(Guid operationId, string ownerUserId);
    Task<(int Synced, int Conflicts, int Failed)> SyncNowAsync(string ownerUserId, Func<SyncBatchRequest, Task<SyncBatchResponse>> submitBatch);
}

public class LocalSyncService : ISyncQueue
{
    private readonly LocalDbContext _db;
    private bool _initialized;

    public LocalSyncService(LocalDbContext db)
    {
        _db = db;
    }

    private async Task EnsureDbAsync()
    {
        if (_initialized) return;
        await _db.Database.EnsureCreatedAsync();
        _initialized = true;
    }

    public async Task CacheSummariesAsync(string ownerUserId, IEnumerable<RequestSummaryResponse> items)
    {
        await EnsureDbAsync();
        // Remove non-draft cached summaries for this user and replace with fresh server snapshot
        var existing = await _db.CachedRequestSummaries
            .Where(x => x.OwnerUserId == ownerUserId && !x.IsLocalDraft)
            .ToListAsync();
        _db.CachedRequestSummaries.RemoveRange(existing);

        foreach (var item in items)
        {
            _db.CachedRequestSummaries.Add(new CachedRequestSummary
            {
                CacheKey = $"{ownerUserId}_{item.Id}",
                RequestId = item.Id,
                OwnerUserId = ownerUserId,
                Title = item.Title,
                CategoryName = item.CategoryName,
                ResidentDisplayName = item.ResidentDisplayName,
                TechnicianDisplayName = item.TechnicianDisplayName,
                Priority = item.Priority,
                Status = item.Status,
                CreatedAtUtc = item.CreatedAtUtc,
                UpdatedAtUtc = item.UpdatedAtUtc,
                IsLocalDraft = false
            });
        }

        await UpdateLastSyncMetadataAsync(ownerUserId);
        await _db.SaveChangesAsync();
    }

    public async Task<List<RequestSummaryResponse>> GetCachedSummariesAsync(string ownerUserId)
    {
        await EnsureDbAsync();
        var rows = await _db.CachedRequestSummaries
            .AsNoTracking()
            .Where(x => x.OwnerUserId == ownerUserId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync();

        return rows.Select(r => new RequestSummaryResponse(
            r.RequestId, r.Title, r.CategoryName, r.ResidentDisplayName,
            r.TechnicianDisplayName, r.Priority, r.Status, r.CreatedAtUtc, r.UpdatedAtUtc)).ToList();
    }

    public async Task CacheDetailAsync(string ownerUserId, RequestDetailResponse detail)
    {
        await EnsureDbAsync();
        var key = $"{ownerUserId}_{detail.Id}";
        var existing = await _db.CachedRequestDetails.FindAsync(key);
        var json = JsonSerializer.Serialize(detail);
        if (existing == null)
        {
            _db.CachedRequestDetails.Add(new CachedRequestDetail
            {
                CacheKey = key,
                RequestId = detail.Id,
                OwnerUserId = ownerUserId,
                DetailJson = json,
                CachedAtUtc = DateTime.UtcNow
            });
        }
        else
        {
            existing.DetailJson = json;
            existing.CachedAtUtc = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
    }

    public async Task<RequestDetailResponse?> GetCachedDetailAsync(string ownerUserId, Guid requestId)
    {
        await EnsureDbAsync();
        var key = $"{ownerUserId}_{requestId}";
        var row = await _db.CachedRequestDetails.AsNoTracking().FirstOrDefaultAsync(x => x.CacheKey == key);
        return row == null ? null : JsonSerializer.Deserialize<RequestDetailResponse>(row.DetailJson);
    }

    public async Task CacheCategoriesAsync(IEnumerable<CategoryResponse> categories)
    {
        await EnsureDbAsync();
        var all = await _db.CachedCategories.ToListAsync();
        _db.CachedCategories.RemoveRange(all);
        foreach (var c in categories)
        {
            _db.CachedCategories.Add(new CachedCategory
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                RequestCount = c.RequestCount
            });
        }
        await _db.SaveChangesAsync();
    }

    public async Task<List<CategoryResponse>> GetCachedCategoriesAsync()
    {
        await EnsureDbAsync();
        var rows = await _db.CachedCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        return rows.Select(c => new CategoryResponse(c.Id, c.Name, c.Description, c.IsActive, c.RequestCount)).ToList();
    }

    public async Task EnqueueDraftRequestAsync(string ownerUserId, string displayName, CreateRequestRequest draft, string categoryName)
    {
        await EnsureDbAsync();
        var draftId = Guid.NewGuid();
        _db.CachedRequestSummaries.Add(new CachedRequestSummary
        {
            CacheKey = $"{ownerUserId}_{draftId}",
            RequestId = draftId,
            OwnerUserId = ownerUserId,
            Title = $"[Local Draft] {draft.Title}",
            CategoryName = categoryName,
            ResidentDisplayName = displayName,
            Priority = draft.Priority,
            Status = RequestStatus.Submitted,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
            IsLocalDraft = true
        });
        await EnqueueAsync(ownerUserId, OperationType.CreateRequest, draft);
    }

    public async Task EnqueueAsync(string ownerUserId, OperationType opType, object payload)
    {
        await EnsureDbAsync();
        _db.SyncQueueItems.Add(new SyncQueueItem
        {
            OperationId = Guid.NewGuid(),
            OwnerUserId = ownerUserId,
            OperationType = opType,
            Payload = JsonSerializer.Serialize(payload),
            CreatedAtUtc = DateTime.UtcNow,
            RetryCount = 0,
            SyncStatus = SyncStatus.Pending
        });
        await _db.SaveChangesAsync();
    }

    public async Task<int> GetPendingCountAsync(string ownerUserId)
    {
        await EnsureDbAsync();
        return await _db.SyncQueueItems.CountAsync(x =>
            x.OwnerUserId == ownerUserId &&
            (x.SyncStatus == SyncStatus.Pending || x.SyncStatus == SyncStatus.Failed || x.SyncStatus == SyncStatus.Conflict));
    }

    public async Task<List<SyncQueueItem>> GetQueueItemsAsync(string ownerUserId)
    {
        await EnsureDbAsync();
        return await _db.SyncQueueItems
            .AsNoTracking()
            .Where(x => x.OwnerUserId == ownerUserId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync();
    }

    public async Task<DateTime?> GetLastSyncTimeAsync(string ownerUserId)
    {
        await EnsureDbAsync();
        var meta = await _db.LocalSyncMetadata.AsNoTracking().FirstOrDefaultAsync(x => x.OwnerUserId == ownerUserId);
        return meta?.LastSynchronizedAtUtc;
    }

    public async Task RetryItemAsync(Guid operationId, string ownerUserId)
    {
        await EnsureDbAsync();
        var item = await _db.SyncQueueItems.FirstOrDefaultAsync(x => x.OperationId == operationId && x.OwnerUserId == ownerUserId);
        if (item != null)
        {
            item.SyncStatus = SyncStatus.Pending;
            item.LastError = null;
            await _db.SaveChangesAsync();
        }
    }

    public async Task<(int Synced, int Conflicts, int Failed)> SyncNowAsync(
        string ownerUserId, Func<SyncBatchRequest, Task<SyncBatchResponse>> submitBatch)
    {
        await EnsureDbAsync();
        var pending = await _db.SyncQueueItems
            .Where(x => x.OwnerUserId == ownerUserId &&
                        (x.SyncStatus == SyncStatus.Pending || x.SyncStatus == SyncStatus.Syncing || x.SyncStatus == SyncStatus.Failed))
            .OrderBy(x => x.CreatedAtUtc)
            .ToListAsync();

        if (!pending.Any()) return (0, 0, 0);

        foreach (var item in pending)
            item.SyncStatus = SyncStatus.Syncing;
        await _db.SaveChangesAsync();

        var batchReq = new SyncBatchRequest(pending.Select(p =>
            new SyncOperationRequest(p.OperationId, p.OperationType, p.Payload)));

        int synced = 0, conflicts = 0, failed = 0;

        try
        {
            var response = await submitBatch(batchReq);
            foreach (var res in response.Results)
            {
                var item = pending.FirstOrDefault(p => p.OperationId == res.OperationId);
                if (item == null) continue;

                if (res.ResultPayload.Contains("\"conflict\":true", StringComparison.OrdinalIgnoreCase))
                {
                    item.SyncStatus = SyncStatus.Conflict;
                    item.LastError = ExtractError(res.ResultPayload);
                    conflicts++;
                }
                else if (res.ResultPayload.Contains("\"error\":", StringComparison.OrdinalIgnoreCase))
                {
                    item.SyncStatus = SyncStatus.Failed;
                    item.RetryCount++;
                    item.LastError = ExtractError(res.ResultPayload);
                    failed++;
                }
                else
                {
                    item.SyncStatus = SyncStatus.Synced;
                    item.LastError = null;
                    synced++;
                }
            }

            // Remove local drafts once synced
            if (synced > 0)
            {
                var drafts = await _db.CachedRequestSummaries
                    .Where(x => x.OwnerUserId == ownerUserId && x.IsLocalDraft)
                    .ToListAsync();
                _db.CachedRequestSummaries.RemoveRange(drafts);
            }

            await UpdateLastSyncMetadataAsync(ownerUserId);
            await _db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            foreach (var item in pending)
            {
                item.SyncStatus = SyncStatus.Failed;
                item.RetryCount++;
                item.LastError = ex.Message;
                failed++;
            }
            await _db.SaveChangesAsync();
        }

        return (synced, conflicts, failed);
    }

    private async Task UpdateLastSyncMetadataAsync(string ownerUserId)
    {
        var meta = await _db.LocalSyncMetadata.FindAsync(ownerUserId);
        if (meta == null)
        {
            _db.LocalSyncMetadata.Add(new LocalSyncMetadata
            {
                OwnerUserId = ownerUserId,
                LastSynchronizedAtUtc = DateTime.UtcNow
            });
        }
        else
        {
            meta.LastSynchronizedAtUtc = DateTime.UtcNow;
        }
    }

    private static string ExtractError(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("error", out var err))
                return err.GetString() ?? json;
        }
        catch { }
        return json;
    }
}
