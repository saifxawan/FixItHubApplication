using FixItHub.Contracts.Requests;

namespace FixItHub.Application.Interfaces;

/// <summary>
/// ISP: Read-only access to requests.
/// OCP: Alternative implementations (cached, API) implement this without modifying consumers.
/// LSP: All implementations return the same contract shapes.
/// </summary>
public interface IRequestReader
{
    Task<IEnumerable<RequestSummaryResponse>> GetRequestsAsync(
        RequestFilterRequest filter,
        string? residentUserId = null,
        string? technicianUserId = null,
        CancellationToken ct = default);

    Task<RequestDetailResponse?> GetRequestByIdAsync(Guid id, CancellationToken ct = default);
}
