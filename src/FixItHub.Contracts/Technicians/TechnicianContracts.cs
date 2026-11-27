using System.ComponentModel.DataAnnotations;

namespace FixItHub.Contracts.Technicians;

public record UpdateTechnicianRequest(
    [Required, StringLength(100, MinimumLength = 2)] string DisplayName,
    [Phone] string? PhoneNumber,
    bool IsAvailable
);

public record UpdateTechnicianCategoriesRequest(
    [Required] IEnumerable<int> CategoryIds
);

public record TechnicianResponse(
    int TechnicianProfileId,
    string UserId,
    string DisplayName,
    string Email,
    string? PhoneNumber,
    bool IsAvailable,
    IEnumerable<CategorySkillResponse> Categories
);

public record CategorySkillResponse(
    int CategoryId,
    string CategoryName
);

public record TechnicianFilterRequest(
    string? NameSearch = null,
    int? CategoryId = null,
    bool? IsAvailable = null
);

public record EligibleTechnicianResponse(
    int TechnicianProfileId,
    string DisplayName,
    bool IsAvailable,
    IEnumerable<CategorySkillResponse> Categories
);
