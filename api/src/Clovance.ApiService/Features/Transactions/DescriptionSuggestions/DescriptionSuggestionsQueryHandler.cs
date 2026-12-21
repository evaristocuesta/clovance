using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;

namespace Clovance.ApiService.Features.Transactions.DescriptionSuggestions;

public sealed class DescriptionSuggestionsQueryHandler(ITransactionDescriptionSearch descriptionSearch)
    : IHandler<DescriptionSuggestionsQuery, Result<IReadOnlyList<DescriptionSuggestionDto>>>
{
    public async Task<Result<IReadOnlyList<DescriptionSuggestionDto>>> HandleAsync(
        DescriptionSuggestionsQuery request,
        CancellationToken cancellationToken)
    {
        var rows = await descriptionSearch.FindSuggestionsAsync(
            request.Query.Trim(),
            request.Type,
            request.IncludeAllTypes,
            request.Limit,
            cancellationToken);

        IReadOnlyList<DescriptionSuggestionDto> suggestions = rows
            .Select(row => new DescriptionSuggestionDto(
                row.Description,
                row.LastUsed,
                row.UsageCount,
                row.CategoryId,
                row.CategoryName,
                row.CategoryColor))
            .ToList();

        return Result<IReadOnlyList<DescriptionSuggestionDto>>.Success(suggestions);
    }
}
