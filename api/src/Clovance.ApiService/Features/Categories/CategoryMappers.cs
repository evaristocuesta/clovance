using Clovance.ApiService.Domain.Categories;

namespace Clovance.ApiService.Features.Categories;

public static class CategoryMappers
{
    public static CategoryDto ToDto(this Category category, int usageCount = 0)
    {
        return new(
            category.Id.Value,
            category.Name.Value,
            category.Type,
            category.ParentId?.Value,
            category.Parent?.Name.Value,
            category.Color?.Value,
            category.SortOrder,
            category.IsDeleted,
            usageCount,
            category.Xmin);
    }
}
