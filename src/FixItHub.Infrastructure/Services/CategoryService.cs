using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Categories;
using FixItHub.Domain.Entities;
using FixItHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.Infrastructure.Services;

/// <summary>SRP: Category management only. DIP: Registered as ICategoryService.</summary>
public class CategoryService : ICategoryService
{
    private readonly AppDbContext _db;
    private readonly IUnitOfWork _uow;

    public CategoryService(AppDbContext db, IUnitOfWork uow)
    {
        _db = db;
        _uow = uow;
    }

    public async Task<IEnumerable<CategoryResponse>> GetCategoriesAsync(
        CategoryFilterRequest filter, CancellationToken ct = default)
    {
        var query = _db.ServiceCategories.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.NameSearch))
            query = query.Where(c => c.NormalizedName.Contains(filter.NameSearch.ToUpperInvariant()));

        if (filter.IsActive.HasValue)
            query = query.Where(c => c.IsActive == filter.IsActive.Value);

        return await query
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(
                c.Id,
                c.Name,
                c.Description,
                c.IsActive,
                c.Requests.Count
            ))
            .ToListAsync(ct);
    }

    public async Task<CategoryResponse?> GetCategoryByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.ServiceCategories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.Description, c.IsActive, c.Requests.Count))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<CategoryResponse> CreateCategoryAsync(
        CreateCategoryRequest request, CancellationToken ct = default)
    {
        var normalized = request.Name.ToUpperInvariant().Trim();
        if (await _db.ServiceCategories.AnyAsync(c => c.NormalizedName == normalized, ct))
            throw new InvalidOperationException($"A category named '{request.Name}' already exists.");

        var entity = new ServiceCategory
        {
            Name = request.Name.Trim(),
            NormalizedName = normalized,
            Description = request.Description,
            IsActive = true
        };

        _db.ServiceCategories.Add(entity);
        await _uow.SaveChangesAsync(ct);

        return new CategoryResponse(entity.Id, entity.Name, entity.Description, entity.IsActive, 0);
    }

    public async Task<CategoryResponse> UpdateCategoryAsync(
        int id, UpdateCategoryRequest request, CancellationToken ct = default)
    {
        var entity = await _db.ServiceCategories.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Category not found.");

        var normalized = request.Name.ToUpperInvariant().Trim();
        if (await _db.ServiceCategories.AnyAsync(c => c.NormalizedName == normalized && c.Id != id, ct))
            throw new InvalidOperationException($"A category named '{request.Name}' already exists.");

        entity.Name = request.Name.Trim();
        entity.NormalizedName = normalized;
        entity.Description = request.Description;

        await _uow.SaveChangesAsync(ct);
        return await GetCategoryByIdAsync(id, ct) ?? throw new InvalidOperationException("Failed to reload.");
    }

    public async Task DeleteCategoryAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.ServiceCategories.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Category not found.");

        var hasRequests = await _db.MaintenanceRequests.AnyAsync(r => r.CategoryId == id, ct);
        if (hasRequests)
            throw new InvalidOperationException("Cannot delete a category that has existing requests.");

        _db.ServiceCategories.Remove(entity);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<CategoryResponse> SetActivationAsync(int id, bool isActive, CancellationToken ct = default)
    {
        var entity = await _db.ServiceCategories.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Category not found.");

        entity.IsActive = isActive;
        await _uow.SaveChangesAsync(ct);
        return await GetCategoryByIdAsync(id, ct) ?? throw new InvalidOperationException("Failed to reload.");
    }
}
