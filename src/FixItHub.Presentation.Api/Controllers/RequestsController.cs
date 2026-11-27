using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FixItHub.Presentation.Api.Controllers;

[ApiController]
[Route("api/requests")]
[Authorize]
public class RequestsController : ControllerBase
{
    private readonly IRequestReader _reader;
    private readonly IRequestWorkflow _workflow;
    private readonly IWorkUpdateService _workUpdates;

    public RequestsController(IRequestReader reader, IRequestWorkflow workflow, IWorkUpdateService workUpdates)
    {
        _reader = reader;
        _workflow = workflow;
        _workUpdates = workUpdates;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsResident => User.IsInRole("Resident");
    private bool IsTechnician => User.IsInRole("Technician");
    private bool IsCoordinator => User.IsInRole("Coordinator");

    /// <summary>GET /api/requests — Residents see own, Technicians see assigned, Coordinators see all.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] RequestFilterRequest filter, CancellationToken ct)
    {
        string? residentFilter = IsResident && !IsCoordinator ? UserId : null;
        string? techFilter = IsTechnician && !IsCoordinator ? UserId : null;
        return Ok(await _reader.GetRequestsAsync(filter, residentFilter, techFilter, ct));
    }

    /// <summary>GET /api/requests/{id}</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var req = await _reader.GetRequestByIdAsync(id, ct);
        if (req is null) return NotFound();

        if (IsCoordinator) return Ok(req);
        if (IsResident && req.ResidentId == UserId) return Ok(req);
        if (IsTechnician)
        {
            var assigned = await _reader.GetRequestsAsync(new RequestFilterRequest(PageSize: 100), technicianUserId: UserId, ct: ct);
            if (assigned.Any(r => r.Id == id)) return Ok(req);
        }

        return Forbid();
    }

    /// <summary>POST /api/requests — Resident creates a new request.</summary>
    [HttpPost]
    [Authorize(Roles = "Resident")]
    public async Task<IActionResult> Create([FromBody] CreateRequestRequest request, CancellationToken ct)
    {
        try
        {
            var created = await _workflow.CreateRequestAsync(request, UserId, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }

    /// <summary>PUT /api/requests/{id} — Resident edits own Submitted request.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Resident")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateRequestRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _workflow.UpdateRequestAsync(id, request, UserId, ct));
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    /// <summary>POST /api/requests/{id}/cancel — Resident cancels own Submitted request.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "Resident")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        try
        {
            await _workflow.CancelRequestAsync(id, UserId, ct);
            return NoContent();
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    /// <summary>POST /api/requests/{id}/assign — Coordinator assigns an eligible technician.</summary>
    [HttpPost("{id:guid}/assign")]
    [Authorize(Roles = "Coordinator")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignRequestRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _workflow.AssignTechnicianAsync(id, request.TechnicianProfileId, UserId, ct));
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    /// <summary>POST /api/requests/{id}/start — Assigned Technician starts work.</summary>
    [HttpPost("{id:guid}/start")]
    [Authorize(Roles = "Technician")]
    public async Task<IActionResult> Start(Guid id, CancellationToken ct)
    {
        try
        {
            return Ok(await _workflow.StartWorkAsync(id, UserId, ct));
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    /// <summary>POST /api/requests/{id}/complete — Technician completes the request (atomic transaction).</summary>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Roles = "Technician")]
    public async Task<IActionResult> Complete(Guid id, [FromBody] CompleteRequestRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _workflow.CompleteWorkAsync(id, request, UserId, ct));
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    // ---- Work Updates ----

    /// <summary>GET /api/requests/{id}/updates</summary>
    [HttpGet("{id:guid}/updates")]
    public async Task<IActionResult> GetUpdates(Guid id, CancellationToken ct)
    {
        var req = await _reader.GetRequestByIdAsync(id, ct);
        if (req is null) return NotFound();

        if (!IsCoordinator)
        {
            if (IsResident && req.ResidentId != UserId) return Forbid();
            if (IsTechnician)
            {
                var assigned = await _reader.GetRequestsAsync(new RequestFilterRequest(PageSize: 100), technicianUserId: UserId, ct: ct);
                if (!assigned.Any(r => r.Id == id)) return Forbid();
            }
        }

        return Ok(await _workUpdates.GetUpdatesAsync(id, UserId, ct));
    }

    /// <summary>POST /api/requests/{id}/updates — Technician adds a work note.</summary>
    [HttpPost("{id:guid}/updates")]
    [Authorize(Roles = "Technician")]
    public async Task<IActionResult> AddUpdate(Guid id, [FromBody] AddWorkUpdateRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _workUpdates.AddUpdateAsync(id, request, UserId, ct));
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }
}
