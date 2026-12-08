using Clovance.ApiService.Domain.Categories;

namespace Clovance.ApiService.Features.Categories.GetCategories;

public sealed record GetCategoriesQuery(
    CategoryType? Type,
    bool IncludeArchived = false);

public sealed record GetCategoriesResult(IReadOnlyList<CategoryDto> Categories);
