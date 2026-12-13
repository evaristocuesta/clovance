using Clovance.ApiService.Domain.Categories;

namespace Clovance.ApiService.Features.Categories;

public sealed record CategoryDto(
    Guid Id,
    string Name,
    CategoryType Type,
    Guid? ParentId,
    string? ParentName,
    string? Color,
    int SortOrder,
    bool IsArchived,
    int UsageCount,
    uint Version);
