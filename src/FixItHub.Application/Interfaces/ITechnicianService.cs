using FixItHub.Contracts.Technicians;

namespace FixItHub.Application.Interfaces;

/// <summary>ISP: Technician management isolated from request workflow concerns.</summary>
public interface ITechnicianService
{
    Task<IEnumerable<TechnicianResponse>> GetTechniciansAsync(TechnicianFilterRequest filter, CancellationToken ct = default);
    Task<TechnicianResponse?> GetTechnicianByIdAsync(int technicianProfileId, CancellationToken ct = default);
    Task<TechnicianResponse> UpdateTechnicianAsync(int technicianProfileId, UpdateTechnicianRequest request, CancellationToken ct = default);
    Task<TechnicianResponse> UpdateCategoriesAsync(int technicianProfileId, UpdateTechnicianCategoriesRequest request, CancellationToken ct = default);
    Task<IEnumerable<EligibleTechnicianResponse>> GetEligibleTechniciansAsync(int categoryId, CancellationToken ct = default);
}
