using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Technicians;
using FixItHub.Domain.Entities;
using FixItHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.Infrastructure.Services;

/// <summary>SRP: Technician management only. DIP: Registered as ITechnicianService.</summary>
public class TechnicianService : ITechnicianService
{
    private readonly AppDbContext _db;
    private readonly IUnitOfWork _uow;

    public TechnicianService(AppDbContext db, IUnitOfWork uow)
    {
        _db = db;
        _uow = uow;
    }

    public async Task<IEnumerable<TechnicianResponse>> GetTechniciansAsync(
        TechnicianFilterRequest filter, CancellationToken ct = default)
    {
        // API-side filtering
        var query = _db.TechnicianProfiles
            .AsNoTracking()
            .Include(t => t.User)
            .Include(t => t.TechnicianCategories)
                .ThenInclude(tc => tc.ServiceCategory)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.NameSearch))
            query = query.Where(t => t.User.DisplayName.Contains(filter.NameSearch));

        if (filter.CategoryId.HasValue)
            query = query.Where(t => t.TechnicianCategories.Any(tc => tc.ServiceCategoryId == filter.CategoryId.Value));

        if (filter.IsAvailable.HasValue)
            query = query.Where(t => t.IsAvailable == filter.IsAvailable.Value);

        return await query
            .Select(t => new TechnicianResponse(
                t.Id,
                t.ApplicationUserId,
                t.User.DisplayName,
                t.User.Email!,
                t.User.PhoneNumber,
                t.IsAvailable,
                t.TechnicianCategories.Select(tc => new CategorySkillResponse(tc.ServiceCategoryId, tc.ServiceCategory.Name))
            ))
            .ToListAsync(ct);
    }

    public async Task<TechnicianResponse?> GetTechnicianByIdAsync(int technicianProfileId, CancellationToken ct = default)
    {
        return await _db.TechnicianProfiles
            .AsNoTracking()
            .Where(t => t.Id == technicianProfileId)
            .Select(t => new TechnicianResponse(
                t.Id, t.ApplicationUserId, t.User.DisplayName, t.User.Email!,
                t.User.PhoneNumber, t.IsAvailable,
                t.TechnicianCategories.Select(tc => new CategorySkillResponse(tc.ServiceCategoryId, tc.ServiceCategory.Name))
            ))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<TechnicianResponse> UpdateTechnicianAsync(
        int technicianProfileId, UpdateTechnicianRequest request, CancellationToken ct = default)
    {
        var profile = await _db.TechnicianProfiles
            .Include(t => t.User)
            .SingleOrDefaultAsync(t => t.Id == technicianProfileId, ct)
            ?? throw new KeyNotFoundException("Technician not found.");

        profile.User.DisplayName = request.DisplayName;
        profile.User.PhoneNumber = request.PhoneNumber;
        profile.User.UpdatedAtUtc = DateTime.UtcNow;
        profile.IsAvailable = request.IsAvailable;
        profile.UpdatedAtUtc = DateTime.UtcNow;

        await _uow.SaveChangesAsync(ct);
        return await GetTechnicianByIdAsync(technicianProfileId, ct) ?? throw new InvalidOperationException("Failed to reload.");
    }

    public async Task<TechnicianResponse> UpdateCategoriesAsync(
        int technicianProfileId, UpdateTechnicianCategoriesRequest request, CancellationToken ct = default)
    {
        var profile = await _db.TechnicianProfiles
            .Include(t => t.TechnicianCategories)
            .SingleOrDefaultAsync(t => t.Id == technicianProfileId, ct)
            ?? throw new KeyNotFoundException("Technician not found.");

        // Replace all existing skill mappings
        _db.TechnicianCategories.RemoveRange(profile.TechnicianCategories);

        var newCategories = request.CategoryIds.Select(cid => new TechnicianCategory
        {
            TechnicianProfileId = technicianProfileId,
            ServiceCategoryId = cid
        });
        await _db.TechnicianCategories.AddRangeAsync(newCategories, ct);

        await _uow.SaveChangesAsync(ct);
        return await GetTechnicianByIdAsync(technicianProfileId, ct) ?? throw new InvalidOperationException("Failed to reload.");
    }

    public async Task<IEnumerable<EligibleTechnicianResponse>> GetEligibleTechniciansAsync(
        int categoryId, CancellationToken ct = default)
    {
        return await _db.TechnicianProfiles
            .AsNoTracking()
            .Where(t => t.IsAvailable && t.TechnicianCategories.Any(tc => tc.ServiceCategoryId == categoryId))
            .Select(t => new EligibleTechnicianResponse(
                t.Id,
                t.User.DisplayName,
                t.IsAvailable,
                t.TechnicianCategories.Select(tc => new CategorySkillResponse(tc.ServiceCategoryId, tc.ServiceCategory.Name))
            ))
            .ToListAsync(ct);
    }
}
