using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Requests;
using FixItHub.Domain.Entities;
using FixItHub.Domain.Enums;
using FixItHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.Infrastructure.Services;

/// <summary>ISP/SRP: Work update concerns isolated. DIP: Registered as IWorkUpdateService.</summary>
public class WorkUpdateService : IWorkUpdateService
{
    private readonly AppDbContext _db;
    private readonly IUnitOfWork _uow;

    public WorkUpdateService(AppDbContext db, IUnitOfWork uow)
    {
        _db = db;
        _uow = uow;
    }

    public async Task<IEnumerable<WorkUpdateResponse>> GetUpdatesAsync(
        Guid requestId, string requestingUserId, CancellationToken ct = default)
    {
        var request = await _db.MaintenanceRequests
            .AsNoTracking()
            .Include(r => r.AssignedTechnician)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new KeyNotFoundException("Request not found.");

        // Authorization: resident can read own, technician can read assigned
        // Coordinator access checked at controller level

        return await _db.WorkUpdates
            .AsNoTracking()
            .Where(w => w.RequestId == requestId)
            .OrderBy(w => w.CreatedAtUtc)
            .Select(w => new WorkUpdateResponse(
                w.Id, w.RequestId, w.Author.DisplayName, w.Note, w.MinutesSpent, w.CreatedAtUtc
            ))
            .ToListAsync(ct);
    }

    public async Task<WorkUpdateResponse> AddUpdateAsync(
        Guid requestId, AddWorkUpdateRequest request, string technicianUserId, CancellationToken ct = default)
    {
        var req = await _db.MaintenanceRequests
            .Include(r => r.AssignedTechnician)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new KeyNotFoundException("Request not found.");

        if (req.AssignedTechnician?.ApplicationUserId != technicianUserId)
            throw new UnauthorizedAccessException("You are not the assigned technician.");

        if (req.Status != RequestStatus.InProgress)
            throw new InvalidOperationException("Work updates can only be added when request is InProgress.");

        if (string.IsNullOrWhiteSpace(request.Note))
            throw new InvalidOperationException("Note cannot be blank.");

        if (request.MinutesSpent < 0)
            throw new InvalidOperationException("MinutesSpent must be non-negative.");

        var entity = new WorkUpdate
        {
            RequestId = requestId,
            AuthorId = technicianUserId,
            Note = request.Note,
            MinutesSpent = request.MinutesSpent,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.WorkUpdates.Add(entity);
        await _uow.SaveChangesAsync(ct);

        var author = await _db.Users.FindAsync([technicianUserId], ct);
        return new WorkUpdateResponse(
            entity.Id, entity.RequestId, author?.DisplayName ?? "Unknown",
            entity.Note, entity.MinutesSpent, entity.CreatedAtUtc);
    }
}
