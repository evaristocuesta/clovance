using Clovance.ApiService.Domain.Categories;

namespace Clovance.ApiService.Features.Summary.GetCategoryBreakdown;

public sealed record GetCategoryBreakdownQuery(
    int? Month,
    int? Year,
    string Currency,
    string? Type = null,
    Guid? AccountId = null);

/// <summary>
/// One slice of the month breakdown. Amounts assigned to a child category are rolled up into
/// its root, so <see cref="CategoryId"/> is always a root category. Transactions without a
/// category are grouped into a single slice with no id, name or color.
/// </summary>
public sealed record CategoryBreakdownSlice(
    Guid? CategoryId,
    string? Name,
    string? Color,
    decimal Amount,
    decimal Percentage);

public sealed record GetCategoryBreakdownResult(
    int Year,
    int Month,
    CategoryType Type,
    string Currency,
    decimal Total,
    List<CategoryBreakdownSlice> Slices);
