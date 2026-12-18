using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Accounts.GetAccounts;

public class GetAccountsQueryHandler : IHandler<GetAccountsQuery, Result<GetAccountsResult>>
{
    private readonly ClovanceDbContext _dbContext;

    public GetAccountsQueryHandler(ClovanceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<GetAccountsResult>> HandleAsync(GetAccountsQuery command, CancellationToken cancellationToken)
    {
        var accounts = await _dbContext
            .Accounts
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var balances = await AccountBalanceQueries.GetBalancesAsync(
            _dbContext,
            AccountBalanceQueries.GetCutoffDate(DateTime.UtcNow),
            cancellationToken);

        var accountDtos = accounts
            .Select(account => account.ToDto(
                balance: account.IsDeleted ? 0m : balances.GetValueOrDefault(account.Id.Value)))
            .ToList();

        return Result<GetAccountsResult>.Success(new GetAccountsResult(accountDtos));
    }
}
