using FixItHub.Contracts.Requests;

namespace FixItHub.Application.Interfaces;

/// <summary>
/// ISP: Workflow-mutation operations separated from read operations.
/// SRP: This interface covers request lifecycle transitions only.
/// </summary>
public interface IRequestWorkflow
{
    Task<RequestDetailResponse> CreateRequestAsync(CreateRequestRequest request, string residentId, CancellationToken ct = default);
    Task<RequestDetailResponse> UpdateRequestAsync(Guid id, UpdateRequestRequest request, string residentId, CancellationToken ct = default);
    Task CancelRequestAsync(Guid id, string residentId, CancellationToken ct = default);
    Task<RequestDetailResponse> AssignTechnicianAsync(Guid id, int technicianProfileId, string coordinatorId, CancellationToken ct = default);
    Task<RequestDetailResponse> StartWorkAsync(Guid id, string technicianUserId, CancellationToken ct = default);
    Task<RequestDetailResponse> CompleteWorkAsync(Guid id, CompleteRequestRequest request, string technicianUserId, CancellationToken ct = default);
}
