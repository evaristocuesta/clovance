using Clovance.ApiService.Domain.Transactions;

namespace Clovance.ApiService.Infrastructure.Database;

public interface ITransactionDescriptionSearch
{
    /// <summary>
    /// Returns a composable query for transactions whose descriptions contain the search text literally.
    /// The query remains deferred so callers can keep filtering and paging in the database.
    /// </summary>
    IQueryable<TransactionId> FindMatchingTransactionIds(string searchText);

    Task<IReadOnlyList<DescriptionSuggestionRow>> FindSuggestionsAsync(
        string searchText,
        TransactionType? type,
        bool includeAllTypes,
        int limit,
        CancellationToken cancellationToken);
}

public sealed class DescriptionSuggestionRow
{
    public string Description { get; set; } = string.Empty;

    public DateOnly LastUsed { get; set; }

    public int UsageCount { get; set; }

    public Guid? CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public string? CategoryColor { get; set; }
}
