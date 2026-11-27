using FixItHub.Contracts.Requests;

namespace FixItHub.Application.Interfaces;

/// <summary>ISP: Work-update concerns isolated from main request workflow.</summary>
public interface IWorkUpdateService
{
    Task<IEnumerable<WorkUpdateResponse>> GetUpdatesAsync(Guid requestId, string requestingUserId, CancellationToken ct = default);
    Task<WorkUpdateResponse> AddUpdateAsync(Guid requestId, AddWorkUpdateRequest request, string technicianUserId, CancellationToken ct = default);
}
