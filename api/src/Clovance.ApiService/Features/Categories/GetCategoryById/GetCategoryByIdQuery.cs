namespace Clovance.ApiService.Features.Categories.GetCategoryById;

public sealed record GetCategoryByIdQuery(Guid Id);

public sealed record GetCategoryByIdResult(CategoryDto Category);
