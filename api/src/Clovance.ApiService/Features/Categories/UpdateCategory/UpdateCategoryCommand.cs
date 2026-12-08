namespace Clovance.ApiService.Features.Categories.UpdateCategory;

public sealed record UpdateCategoryRequest(
    string Name,
    Guid? ParentId,
    string? Color,
    uint Version);

public sealed record UpdateCategoryCommand(
    Guid Id,
    string Name,
    Guid? ParentId,
    string? Color,
    uint Version);

public sealed record UpdateCategoryResult(CategoryDto Category);
