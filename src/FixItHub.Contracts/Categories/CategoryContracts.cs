using System.ComponentModel.DataAnnotations;

namespace FixItHub.Contracts.Categories;

public record CreateCategoryRequest(
    [Required, StringLength(100, MinimumLength = 2)] string Name,
    [StringLength(500)] string Description = ""
);

public record UpdateCategoryRequest(
    [Required, StringLength(100, MinimumLength = 2)] string Name,
    [StringLength(500)] string Description = ""
);

public record SetActivationRequest(
    bool IsActive
);

public record CategoryResponse(
    int Id,
    string Name,
    string Description,
    bool IsActive,
    int RequestCount
);

public record CategoryFilterRequest(
    string? NameSearch = null,
    bool? IsActive = null
);
