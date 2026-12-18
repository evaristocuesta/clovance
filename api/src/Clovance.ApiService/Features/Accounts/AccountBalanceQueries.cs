using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Accounts;

internal static class AccountBalanceQueries
{
    /// <summary>
    /// Account balances include every transaction dated up to and including today (UTC).
    /// Transactions dated in the future, including a future opening balance, do not count
    /// until their date arrives.
    /// </summary>
    public static DateOnly GetCutoffDate(DateTime utcNow)
    {
        return DateOnly.FromDateTime(utcNow);
    }

    public static async Task<Dictionary<Guid, decimal>> GetBalancesAsync(
        ClovanceDbContext context,
        DateOnly cutoff,
        CancellationToken cancellationToken)
    {
        var cutoffDate = TransactionDate.Create(cutoff);

        var rows = await context
            .Transactions
            .AsNoTracking()
            .Where(t => t.Date <= cutoffDate)
            .Select(t => new { t.AccountId, t.Amount })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(row => row.AccountId.Value)
            .ToDictionary(group => group.Key, group => group.Sum(row => row.Amount.Value));
    }

    public static async Task<decimal> GetBalanceAsync(
        ClovanceDbContext context,
        Account account,
        DateOnly cutoff,
        CancellationToken cancellationToken)
    {
        if (account.IsDeleted)
        {
            return 0m;
        }

        var cutoffDate = TransactionDate.Create(cutoff);

        var amounts = await context
            .Transactions
            .AsNoTracking()
            .Where(t => t.AccountId == account.Id && t.Date <= cutoffDate)
            .Select(t => t.Amount)
            .ToListAsync(cancellationToken);

        return amounts.Sum(amount => amount.Value);
    }
}
