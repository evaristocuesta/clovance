using Clovance.ApiService.Domain.Categories;

namespace Clovance.ApiService.Features.Categories.CreateCategory;

public sealed record CreateCategoryCommand(
    string Name,
    CategoryType Type,
    Guid? ParentId,
    string? Color);

public sealed record CreateCategoryResult(CategoryDto Category);
