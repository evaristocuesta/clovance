using Clovance.ApiService.Domain.Transactions;

namespace Clovance.ApiService.Features.Transactions.DescriptionSuggestions;

public sealed record DescriptionSuggestionsQuery(
    string Query,
    TransactionType? Type,
    int Limit = 8,
    bool IncludeAllTypes = false);

public sealed record DescriptionSuggestionDto(
    string Description,
    DateOnly LastUsed,
    int UsageCount,
    Guid? CategoryId = null,
    string? CategoryName = null,
    string? CategoryColor = null);
