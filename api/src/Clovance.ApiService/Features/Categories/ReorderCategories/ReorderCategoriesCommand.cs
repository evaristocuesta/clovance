namespace Clovance.ApiService.Features.Categories.ReorderCategories;

public sealed record CategoryOrderItem(Guid Id, int SortOrder);

public sealed record ReorderCategoriesCommand(IReadOnlyList<CategoryOrderItem> Items);
