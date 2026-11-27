using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Technicians;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixItHub.Presentation.Api.Controllers;

[ApiController]
[Route("api/technicians")]
[Authorize]
public class TechniciansController : ControllerBase
{
    private readonly ITechnicianService _service;

    public TechniciansController(ITechnicianService service) => _service = service;

    [HttpGet]
    [Authorize(Roles = "Coordinator")]
    public async Task<IActionResult> GetAll([FromQuery] TechnicianFilterRequest filter, CancellationToken ct)
        => Ok(await _service.GetTechniciansAsync(filter, ct));

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Coordinator")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var tech = await _service.GetTechnicianByIdAsync(id, ct);
        return tech is null ? NotFound() : Ok(tech);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Coordinator")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateTechnicianRequest request, CancellationToken ct)
    {
        try { return Ok(await _service.UpdateTechnicianAsync(id, request, ct)); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPut("{id:int}/categories")]
    [Authorize(Roles = "Coordinator")]
    public async Task<IActionResult> UpdateCategories(int id, [FromBody] UpdateTechnicianCategoriesRequest request, CancellationToken ct)
    {
        try { return Ok(await _service.UpdateCategoriesAsync(id, request, ct)); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpGet("eligible")]
    [Authorize(Roles = "Coordinator")]
    public async Task<IActionResult> GetEligible([FromQuery] int categoryId, CancellationToken ct)
        => Ok(await _service.GetEligibleTechniciansAsync(categoryId, ct));
}
