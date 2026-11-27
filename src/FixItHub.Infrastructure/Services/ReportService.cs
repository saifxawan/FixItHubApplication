using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Reports;
using FixItHub.Domain.Enums;
using FixItHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.Infrastructure.Services;

/// <summary>
/// SRP: Reporting only — no mutations.
/// Uses AsNoTracking, GroupBy/Select for aggregation, and DTO projection to avoid N+1 queries.
/// </summary>
public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db) => _db = db;

    public async Task<ReportOverviewResponse> GetOverviewAsync(CancellationToken ct = default)
    {
        var statusGroups = await _db.MaintenanceRequests
            .AsNoTracking()
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var totalMinutes = await _db.WorkUpdates
            .AsNoTracking()
            .SumAsync(w => (int?)w.MinutesSpent, ct) ?? 0;

        int Count(RequestStatus s) => statusGroups.FirstOrDefault(g => g.Status == s)?.Count ?? 0;

        return new ReportOverviewResponse(
            statusGroups.Sum(g => g.Count),
            Count(RequestStatus.Submitted),
            Count(RequestStatus.Assigned),
            Count(RequestStatus.InProgress),
            Count(RequestStatus.Completed),
            Count(RequestStatus.Cancelled),
            totalMinutes
        );
    }

    public async Task<IEnumerable<CategoryReportItem>> GetCategoryReportAsync(CancellationToken ct = default)
    {
        return await _db.ServiceCategories
            .AsNoTracking()
            .OrderByDescending(c => c.Requests.Count())
            .Select(c => new CategoryReportItem(
                c.Id,
                c.Name,
                c.Requests.Count(),
                c.Requests.Count(r => r.Status == RequestStatus.Completed)
            ))
            .ToListAsync(ct);
    }

    public async Task<IEnumerable<TechnicianReportItem>> GetTechnicianReportAsync(CancellationToken ct = default)
    {
        return await _db.TechnicianProfiles
            .AsNoTracking()
            .OrderByDescending(t => t.AssignedRequests.Count(r => r.Status == RequestStatus.Completed))
            .Select(t => new TechnicianReportItem(
                t.Id,
                t.User.DisplayName,
                t.AssignedRequests.Count(r => r.Status == RequestStatus.Completed),
                t.AssignedRequests.SelectMany(r => r.WorkUpdates).Sum(w => (int?)w.MinutesSpent) ?? 0
            ))
            .ToListAsync(ct);
    }
}
