using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Requests;

namespace FixItHub.Presentation.Client.Services;

/// <summary>
/// OCP & LSP: Online API implementation of IRequestReader.
/// </summary>
public class ApiRequestReader : IRequestReader
{
    private readonly ApiClientService _api;

    public ApiRequestReader(ApiClientService api) => _api = api;

    public async Task<IEnumerable<RequestSummaryResponse>> GetRequestsAsync(
        RequestFilterRequest filter,
        string? residentUserId = null,
        string? technicianUserId = null,
        CancellationToken ct = default)
        => await _api.GetRequestsAsync(filter, ct);

    public Task<RequestDetailResponse?> GetRequestByIdAsync(Guid id, CancellationToken ct = default)
        => _api.GetRequestByIdAsync(id);
}

/// <summary>
/// OCP & LSP: Offline SQLite cached implementation of IRequestReader.
/// Honors the exact same IRequestReader contract and DTO shapes.
/// </summary>
public class CachedRequestReader : IRequestReader
{
    private readonly LocalSyncService _sync;
    private readonly ITokenStorageService _storage;

    public CachedRequestReader(LocalSyncService sync, ITokenStorageService storage)
    {
        _sync = sync;
        _storage = storage;
    }

    public async Task<IEnumerable<RequestSummaryResponse>> GetRequestsAsync(
        RequestFilterRequest filter,
        string? residentUserId = null,
        string? technicianUserId = null,
        CancellationToken ct = default)
    {
        var userId = residentUserId ?? technicianUserId ?? await _storage.GetUserIdAsync() ?? string.Empty;
        var items = await _sync.GetCachedSummariesAsync(userId);

        IEnumerable<RequestSummaryResponse> query = items;
        if (!string.IsNullOrWhiteSpace(filter.TitleSearch))
            query = query.Where(r => r.Title.Contains(filter.TitleSearch, StringComparison.OrdinalIgnoreCase));
        if (filter.Status.HasValue)
            query = query.Where(r => r.Status == filter.Status.Value);
        if (filter.Priority.HasValue)
            query = query.Where(r => r.Priority == filter.Priority.Value);

        return query.ToList();
    }

    public async Task<RequestDetailResponse?> GetRequestByIdAsync(Guid id, CancellationToken ct = default)
    {
        var userId = await _storage.GetUserIdAsync() ?? string.Empty;
        return await _sync.GetCachedDetailAsync(userId, id);
    }
}
