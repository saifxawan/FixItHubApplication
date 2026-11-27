using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Requests;
using FixItHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.Infrastructure.Services;

/// <summary>
/// OCP: Implements IRequestReader; a cached version can implement the same interface without modifying consumers.
/// LSP: Returns the same RequestSummaryResponse / RequestDetailResponse shapes as any other IRequestReader.
/// </summary>
public class RequestReaderService : IRequestReader
{
    private readonly AppDbContext _db;

    public RequestReaderService(AppDbContext db) => _db = db;

    public async Task<IEnumerable<RequestSummaryResponse>> GetRequestsAsync(
        RequestFilterRequest filter,
        string? residentUserId = null,
        string? technicianUserId = null,
        CancellationToken ct = default)
    {
        var query = _db.MaintenanceRequests.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(residentUserId))
            query = query.Where(r => r.ResidentId == residentUserId);

        if (!string.IsNullOrWhiteSpace(technicianUserId))
            query = query.Where(r => r.AssignedTechnician != null && r.AssignedTechnician.ApplicationUserId == technicianUserId);

        if (!string.IsNullOrWhiteSpace(filter.TitleSearch))
            query = query.Where(r => r.Title.Contains(filter.TitleSearch));

        if (!string.IsNullOrWhiteSpace(filter.LocationSearch))
            query = query.Where(r => r.Location.Contains(filter.LocationSearch));

        if (filter.Status.HasValue)
            query = query.Where(r => r.Status == filter.Status.Value);

        if (filter.CategoryId.HasValue)
            query = query.Where(r => r.CategoryId == filter.CategoryId.Value);

        if (filter.Priority.HasValue)
            query = query.Where(r => r.Priority == filter.Priority.Value);

        return await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(r => new RequestSummaryResponse(
                r.Id,
                r.Title,
                r.Category.Name,
                r.Resident.DisplayName,
                r.AssignedTechnician != null ? r.AssignedTechnician.User.DisplayName : null,
                r.Priority,
                r.Status,
                r.CreatedAtUtc,
                r.UpdatedAtUtc
            ))
            .ToListAsync(ct);
    }

    public async Task<RequestDetailResponse?> GetRequestByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.MaintenanceRequests
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RequestDetailResponse(
                r.Id,
                r.Title,
                r.Description,
                r.Location,
                r.CategoryId,
                r.Category.Name,
                r.ResidentId,
                r.Resident.DisplayName,
                r.TechnicianProfileId,
                r.AssignedTechnician != null ? r.AssignedTechnician.User.DisplayName : null,
                r.Priority,
                r.Status,
                r.CreatedAtUtc,
                r.UpdatedAtUtc,
                r.CompletedAtUtc,
                r.CompletionSummary,
                r.WorkUpdates.OrderBy(w => w.CreatedAtUtc).Select(w => new WorkUpdateResponse(
                    w.Id, w.RequestId, w.Author.DisplayName, w.Note, w.MinutesSpent, w.CreatedAtUtc))
            ))
            .FirstOrDefaultAsync(ct);
    }
}
