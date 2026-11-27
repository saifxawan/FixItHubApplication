using FixItHub.Application.Interfaces;
using FixItHub.Domain.Entities;
using FixItHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.Infrastructure.Repositories;

/// <summary>
/// SRP: Encapsulates EF Core persistence operations for MaintenanceRequest.
/// </summary>
public class RequestRepository : IRequestRepository
{
    private readonly AppDbContext _db;

    public RequestRepository(AppDbContext db) => _db = db;

    public Task<MaintenanceRequest?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.MaintenanceRequests.FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<MaintenanceRequest?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default)
        => _db.MaintenanceRequests
            .Include(r => r.AssignedTechnician)
            .Include(r => r.WorkUpdates)
            .SingleOrDefaultAsync(r => r.Id == id, ct);

    public async Task AddAsync(MaintenanceRequest request, CancellationToken ct = default)
        => await _db.MaintenanceRequests.AddAsync(request, ct);

    public async Task AddWorkUpdateAsync(WorkUpdate update, CancellationToken ct = default)
        => await _db.WorkUpdates.AddAsync(update, ct);
}
