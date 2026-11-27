using FixItHub.Application.Interfaces;
using FixItHub.Domain.Entities;
using FixItHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.Infrastructure.Repositories;

/// <summary>
/// SRP: Encapsulates EF Core persistence operations for ServiceCategory.
/// </summary>
public class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _db;

    public CategoryRepository(AppDbContext db) => _db = db;

    public Task<ServiceCategory?> GetByIdAsync(int id, CancellationToken ct = default)
        => _db.ServiceCategories.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> ExistsByNormalizedNameAsync(string normalizedName, int? excludeId = null, CancellationToken ct = default)
        => _db.ServiceCategories.AnyAsync(c => c.NormalizedName == normalizedName && (!excludeId.HasValue || c.Id != excludeId.Value), ct);

    public Task<bool> HasRequestsAsync(int categoryId, CancellationToken ct = default)
        => _db.MaintenanceRequests.AnyAsync(r => r.CategoryId == categoryId, ct);

    public async Task AddAsync(ServiceCategory category, CancellationToken ct = default)
        => await _db.ServiceCategories.AddAsync(category, ct);

    public void Remove(ServiceCategory category)
        => _db.ServiceCategories.Remove(category);
}
