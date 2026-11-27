using FixItHub.Domain.Entities;

namespace FixItHub.Application.Interfaces;

/// <summary>
/// SRP: Encapsulates data access queries and persistence for MaintenanceRequest.
/// </summary>
public interface IRequestRepository
{
    Task<MaintenanceRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<MaintenanceRequest?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(MaintenanceRequest request, CancellationToken ct = default);
    Task AddWorkUpdateAsync(WorkUpdate update, CancellationToken ct = default);
}
