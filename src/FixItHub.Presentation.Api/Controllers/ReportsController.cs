using FixItHub.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixItHub.Presentation.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = "Coordinator")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports) => _reports = reports;

    [HttpGet("overview")]
    public async Task<IActionResult> Overview(CancellationToken ct)
        => Ok(await _reports.GetOverviewAsync(ct));

    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct)
        => Ok(await _reports.GetCategoryReportAsync(ct));

    [HttpGet("technicians")]
    public async Task<IActionResult> Technicians(CancellationToken ct)
        => Ok(await _reports.GetTechnicianReportAsync(ct));
}
