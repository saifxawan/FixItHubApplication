using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Sync;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FixItHub.Presentation.Api.Controllers;

[ApiController]
[Route("api/sync")]
[Authorize]
public class SyncController : ControllerBase
{
    private readonly ISyncService _sync;

    public SyncController(ISyncService sync) => _sync = sync;

    /// <summary>POST /api/sync/operations — idempotent offline operation replay.</summary>
    [HttpPost("operations")]
    public async Task<IActionResult> ProcessOperations([FromBody] SyncBatchRequest request, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _sync.ProcessOperationsAsync(request, userId, ct);
        return Ok(result);
    }
}
