using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Features.Summary.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Clovance.ApiService.Infrastructure.ExternalServices;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Summary.GetCategoryBreakdown;

public class GetCategoryBreakdownQueryHandler
    : IHandler<GetCategoryBreakdownQuery, Result<GetCategoryBreakdownResult>>
{
    private readonly ClovanceDbContext _context;
    private readonly ICurrencyConverter _currencyConverter;

    public GetCategoryBreakdownQueryHandler(
        ClovanceDbContext context,
        ICurrencyConverter currencyConverter)
    {
        _context = context;
        _currencyConverter = currencyConverter;
    }

    public async Task<Result<GetCategoryBreakdownResult>> HandleAsync(
        GetCategoryBreakdownQuery query,
        CancellationToken cancellationToken)
    {
        var type = ParseType(query.Type);
        var anchor = new DateOnly(
            query.Year ?? DateTime.UtcNow.Year,
            query.Month ?? DateTime.UtcNow.Month,
            1);

        var from = TransactionDate.Create(anchor);
        var to = TransactionDate.Create(anchor.AddMonths(1).AddDays(-1));
        var transactionTypes = type == CategoryType.Income
            ? new[] { TransactionType.Income }
            : new[] { TransactionType.Expense, TransactionType.LoanPayment };

        var transactions = await _context.Transactions
            .AsNoTracking()
            .Where(t =>
                t.Date >= from &&
                t.Date <= to &&
                transactionTypes.Contains(t.Type) &&
                (query.AccountId == null || t.AccountId == AccountId.Create(query.AccountId.Value)))
            .Select(t => new
            {
                t.Type,
                t.CategoryId,
                t.Amount,
                Currency = t.Account.Currency.Code,
            })
            .ToListAsync(cancellationToken);

        var currencies = transactions
            .Select(t => t.Currency)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var exchangeRates = currencies.Count == 0
            ? new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
            : await TransactionSummaryQueries.GetExchangeRatesAsync(
                currencies,
                query.Currency,
                _currencyConverter,
                cancellationToken);

        // Archived categories are included on purpose: the report must still explain months
        // whose transactions were recorded before the category was archived.
        var categories = await _context.Categories
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var categoriesById = categories.ToDictionary(category => category.Id.Value);

        var buckets = new Dictionary<Guid, SliceAccumulator>();
        var uncategorized = new SliceAccumulator(null, null);

        foreach (var transaction in transactions)
        {
            // A loan payment stores the same category on both legs, but only the negative
            // (outgoing) leg is the expense; the positive leg is the principal reduction.
            if (transaction.Type == TransactionType.LoanPayment && transaction.Amount.Value >= 0)
            {
                continue;
            }

            var rate = exchangeRates.TryGetValue(transaction.Currency, out var exchangeRate)
                ? exchangeRate
                : 1m;
            var amount = Math.Abs(transaction.Amount.Value * rate);

            var root = ResolveRoot(transaction.CategoryId, categoriesById);

            if (root is null)
            {
                uncategorized.Amount += amount;
                continue;
            }

            if (!buckets.TryGetValue(root.Id.Value, out var bucket))
            {
                bucket = new SliceAccumulator(root.Name.Value, root.Color?.Value);
                buckets[root.Id.Value] = bucket;
            }

            bucket.Amount += amount;
        }

        var allBuckets = buckets
            .Select(bucket => new KeyValuePair<Guid?, SliceAccumulator>(bucket.Key, bucket.Value))
            .ToList();

        if (uncategorized.Amount != 0m)
        {
            allBuckets.Add(new KeyValuePair<Guid?, SliceAccumulator>(null, uncategorized));
        }

        var total = allBuckets.Sum(bucket => bucket.Value.Amount);

        var slices = allBuckets
            .Select(bucket => new CategoryBreakdownSlice(
                bucket.Key,
                bucket.Value.Name,
                bucket.Value.Color,
                bucket.Value.Amount,
                total == 0m
                    ? 0m
                    : Math.Round(bucket.Value.Amount / total * 100m, 2, MidpointRounding.AwayFromZero)))
            .OrderByDescending(slice => slice.Amount)
            .ThenBy(slice => slice.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return Result<GetCategoryBreakdownResult>.Success(
            new GetCategoryBreakdownResult(anchor.Year, anchor.Month, type, query.Currency, total, slices));
    }

    private static CategoryType ParseType(string? type)
    {
        return string.Equals(type, nameof(CategoryType.Income), StringComparison.OrdinalIgnoreCase)
            ? CategoryType.Income
            : CategoryType.Expense;
    }

    private static Category? ResolveRoot(
        CategoryId? categoryId,
        IReadOnlyDictionary<Guid, Category> categoriesById)
    {
        if (categoryId is null)
        {
            return null;
        }

        if (!categoriesById.TryGetValue(categoryId.Value.Value, out var category))
        {
            return null;
        }

        if (category.ParentId is not null &&
            categoriesById.TryGetValue(category.ParentId.Value.Value, out var parent))
        {
            return parent;
        }

        return category;
    }

    private sealed class SliceAccumulator(string? name, string? color)
    {
        public string? Name { get; } = name;

        public string? Color { get; } = color;

        public decimal Amount { get; set; }
    }
}
