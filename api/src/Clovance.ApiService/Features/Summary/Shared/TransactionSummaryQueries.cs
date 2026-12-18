using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Infrastructure.ExternalServices;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Summary.Shared;

public static class TransactionSummaryQueries
{
    public static async Task<List<DailyAccountFlow>> GetDailyFlowsAsync(
        IQueryable<Transaction> baseQuery,
        DateOnly from,
        DateOnly to,
        AccountTypeFilter? accountTypeFilter,
        string targetCurrency,
        ICurrencyConverter currencyConverter,
        CancellationToken ct)
    {
        var fromDate = TransactionDate.Create(from);
        var toDate = TransactionDate.Create(to);

        var query = baseQuery
            .Where(t => t.Date >= fromDate && t.Date <= toDate);

        query = ApplyAccountTypeFilter(query, accountTypeFilter);

        var raw = await query
            .Select(t => new { t.Date, t.AccountId, t.Amount, t.Type, t.Account.Currency })
            .ToListAsync(ct);

        var uniqueCurrencies = raw.Select(t => t.Currency.Code).Distinct().ToList();
        var exchangeRates = await GetExchangeRatesAsync(uniqueCurrencies, targetCurrency, currencyConverter, ct);

        return raw
            .GroupBy(t => new { t.Date, t.AccountId })
            .Select(g =>
            {
                var accountCurrency = g.First().Currency.Code;
                var rate = exchangeRates[accountCurrency];
                var income = g.Where(t => t.Type != TransactionType.Transfer && t.Amount.Value > 0).Sum(t => t.Amount.Value);
                var expenses = g.Where(t => t.Type != TransactionType.Transfer && t.Amount.Value < 0).Sum(t => t.Amount.Value);
                var transferIn = g.Where(t => t.Type == TransactionType.Transfer && t.Amount.Value > 0).Sum(t => t.Amount.Value);
                var transferOut = g.Where(t => t.Type == TransactionType.Transfer && t.Amount.Value < 0).Sum(t => t.Amount.Value);

                return new DailyAccountFlow(
                    g.Key.Date.Value,
                    g.Key.AccountId,
                    Income: income * rate,
                    Expenses: expenses * rate,
                    TransferIn: transferIn * rate,
                    TransferOut: transferOut * rate);
            })
            .ToList();
    }

    public static async Task<Dictionary<AccountId, decimal>> GetOpeningBalancesAsync(
        IQueryable<Transaction> baseQuery,
        DateOnly before,
        AccountTypeFilter? accountTypeFilter,
        string targetCurrency,
        ICurrencyConverter currencyConverter,
        CancellationToken ct)
    {
        var beforeDate = TransactionDate.Create(before);

        var query = baseQuery.Where(t => t.Date < beforeDate);

        query = ApplyAccountTypeFilter(query, accountTypeFilter);

        var raw = await query
            .Select(t => new { t.AccountId, t.Amount, t.Account.Currency })
            .ToListAsync(ct);

        var uniqueCurrencies = raw.Select(t => t.Currency.Code).Distinct().ToList();
        var exchangeRates = await GetExchangeRatesAsync(uniqueCurrencies, targetCurrency, currencyConverter, ct);

        return raw
            .GroupBy(t => t.AccountId)
            .ToDictionary(
                g => g.Key,
                g =>
                {
                    var accountCurrency = g.First().Currency.Code;
                    var rate = exchangeRates[accountCurrency];
                    return g.Sum(t => t.Amount.Value) * rate;
                });
    }

    public static async Task<Dictionary<string, decimal>> GetExchangeRatesAsync(
        List<string> currencies,
        string targetCurrency,
        ICurrencyConverter currencyConverter,
        CancellationToken ct)
    {
        if (currencies.Count == 1 && currencies[0].Equals(targetCurrency, StringComparison.OrdinalIgnoreCase))
        {
            return new Dictionary<string, decimal> { [targetCurrency] = 1.0m };
        }

        var rates = await currencyConverter.GetExchangeRatesAsync(targetCurrency, ct);

        var result = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var currency in currencies)
        {
            if (currency.Equals(targetCurrency, StringComparison.OrdinalIgnoreCase))
            {
                result[currency] = 1.0m;
            }
            else if (rates.TryGetValue(currency, out var rate))
            {
                result[currency] = 1.0m / rate;
            }
            else
            {
                throw new InvalidOperationException($"Exchange rate not available for currency: {currency}");
            }
        }

        return result;
    }

    private static IQueryable<Transaction> ApplyAccountTypeFilter(
        IQueryable<Transaction> query,
        AccountTypeFilter? accountTypeFilter)
    {
        return accountTypeFilter switch
        {
            AccountTypeFilter.Asset => query.Where(t =>
                t.Account.Type != AccountType.CreditCard &&
                t.Account.Type != AccountType.Loan &&
                t.Account.Type != AccountType.Mortgage),
            AccountTypeFilter.Liability => query.Where(t =>
                t.Account.Type == AccountType.CreditCard ||
                t.Account.Type == AccountType.Loan ||
                t.Account.Type == AccountType.Mortgage),
            _ => query
        };
    }
}
