using FixItHub.Contracts.Reports;

namespace FixItHub.Application.Interfaces;

/// <summary>ISP: Reporting is a read-only concern, separate from mutation services.</summary>
public interface IReportService
{
    Task<ReportOverviewResponse> GetOverviewAsync(CancellationToken ct = default);
    Task<IEnumerable<CategoryReportItem>> GetCategoryReportAsync(CancellationToken ct = default);
    Task<IEnumerable<TechnicianReportItem>> GetTechnicianReportAsync(CancellationToken ct = default);
}
