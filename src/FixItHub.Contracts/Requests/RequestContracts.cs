using System.ComponentModel.DataAnnotations;
using FixItHub.Domain.Enums;

namespace FixItHub.Contracts.Requests;

// ---- Create / Update ----

public record CreateRequestRequest(
    [Required, StringLength(200, MinimumLength = 3)] string Title,
    [Required, StringLength(2000, MinimumLength = 10)] string Description,
    [Required, StringLength(300, MinimumLength = 2)] string Location,
    [Required] int CategoryId,
    RequestPriority Priority = RequestPriority.Normal
);

public record UpdateRequestRequest(
    [Required, StringLength(200, MinimumLength = 3)] string Title,
    [Required, StringLength(2000, MinimumLength = 10)] string Description,
    [Required, StringLength(300, MinimumLength = 2)] string Location,
    RequestPriority Priority = RequestPriority.Normal
);

public record AssignRequestRequest(
    [Required] int TechnicianProfileId
);

public record CompleteRequestRequest(
    [Required, StringLength(2000, MinimumLength = 5)] string CompletionSummary,
    [Required, StringLength(2000, MinimumLength = 1)] string FinalNote,
    [Range(0, int.MaxValue)] int MinutesSpent
);

// ---- Responses ----

public record RequestSummaryResponse(
    Guid Id,
    string Title,
    string CategoryName,
    string ResidentDisplayName,
    string? TechnicianDisplayName,
    RequestPriority Priority,
    RequestStatus Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc
);

public record RequestDetailResponse(
    Guid Id,
    string Title,
    string Description,
    string Location,
    int CategoryId,
    string CategoryName,
    string ResidentId,
    string ResidentDisplayName,
    int? TechnicianProfileId,
    string? TechnicianDisplayName,
    RequestPriority Priority,
    RequestStatus Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? CompletedAtUtc,
    string? CompletionSummary,
    IEnumerable<WorkUpdateResponse> WorkUpdates
);

public record WorkUpdateResponse(
    int Id,
    Guid RequestId,
    string AuthorDisplayName,
    string Note,
    int MinutesSpent,
    DateTime CreatedAtUtc
);

// ---- Filters ----

public record RequestFilterRequest(
    string? TitleSearch = null,
    string? LocationSearch = null,
    RequestStatus? Status = null,
    int? CategoryId = null,
    RequestPriority? Priority = null,
    int PageNumber = 1,
    int PageSize = 20
);

// ---- Work Update ----

public record AddWorkUpdateRequest(
    [Required, StringLength(2000, MinimumLength = 1)] string Note,
    [Range(0, int.MaxValue)] int MinutesSpent
);
