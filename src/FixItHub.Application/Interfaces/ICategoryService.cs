using FixItHub.Contracts.Categories;

namespace FixItHub.Application.Interfaces;

/// <summary>ISP: Category management isolated from request and technician concerns.</summary>
public interface ICategoryService
{
    Task<IEnumerable<CategoryResponse>> GetCategoriesAsync(CategoryFilterRequest filter, CancellationToken ct = default);
    Task<CategoryResponse?> GetCategoryByIdAsync(int id, CancellationToken ct = default);
    Task<CategoryResponse> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct = default);
    Task<CategoryResponse> UpdateCategoryAsync(int id, UpdateCategoryRequest request, CancellationToken ct = default);
    Task DeleteCategoryAsync(int id, CancellationToken ct = default);
    Task<CategoryResponse> SetActivationAsync(int id, bool isActive, CancellationToken ct = default);
}
