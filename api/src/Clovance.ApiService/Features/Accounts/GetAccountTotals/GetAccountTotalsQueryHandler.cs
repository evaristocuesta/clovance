using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Features.Summary.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Clovance.ApiService.Infrastructure.ExternalServices;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Accounts.GetAccountTotals;

public class GetAccountTotalsQueryHandler : IHandler<GetAccountTotalsQuery, Result<GetAccountTotalsResult>>
{
    private readonly ClovanceDbContext _dbContext;
    private readonly ICurrencyConverter _currencyConverter;

    public GetAccountTotalsQueryHandler(ClovanceDbContext dbContext, ICurrencyConverter currencyConverter)
    {
        _dbContext = dbContext;
        _currencyConverter = currencyConverter;
    }

    public async Task<Result<GetAccountTotalsResult>> HandleAsync(
        GetAccountTotalsQuery query,
        CancellationToken cancellationToken)
    {
        var targetCurrency = query.Currency.ToUpperInvariant();

        var activeAccounts = await _dbContext
            .Accounts
            .AsNoTracking()
            .Where(account => !account.IsDeleted)
            .ToListAsync(cancellationToken);

        if (activeAccounts.Count == 0)
        {
            return Result<GetAccountTotalsResult>.Success(
                new GetAccountTotalsResult(targetCurrency, 0m, 0m, 0m));
        }

        var balances = await AccountBalanceQueries.GetBalancesAsync(
            _dbContext,
            AccountBalanceQueries.GetCutoffDate(DateTime.UtcNow),
            cancellationToken);

        var currencies = activeAccounts
            .Select(account => account.Currency.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var exchangeRates = await TransactionSummaryQueries.GetExchangeRatesAsync(
            currencies,
            targetCurrency,
            _currencyConverter,
            cancellationToken);

        var assets = 0m;
        var liabilities = 0m;

        foreach (var account in activeAccounts)
        {
            var balance = balances.GetValueOrDefault(account.Id.Value) * exchangeRates[account.Currency.Code];

            if (account.IsLiability)
            {
                liabilities += balance;
            }
            else
            {
                assets += balance;
            }
        }

        return Result<GetAccountTotalsResult>.Success(
            new GetAccountTotalsResult(targetCurrency, assets + liabilities, assets, liabilities));
    }
}
