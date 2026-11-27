using FixItHub.Domain.Entities;

namespace FixItHub.Application.Interfaces;

/// <summary>
/// SRP: Encapsulates data access for ServiceCategory.
/// </summary>
public interface ICategoryRepository
{
    Task<ServiceCategory?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<bool> ExistsByNormalizedNameAsync(string normalizedName, int? excludeId = null, CancellationToken ct = default);
    Task<bool> HasRequestsAsync(int categoryId, CancellationToken ct = default);
    Task AddAsync(ServiceCategory category, CancellationToken ct = default);
    void Remove(ServiceCategory category);
}
