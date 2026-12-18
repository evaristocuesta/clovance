using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Accounts.GetAccountById;

public class GetAccountByIdQueryHandler : IHandler<GetAccountByIdQuery, Result<GetAccountByIdResult>>
{
    private readonly ClovanceDbContext _dbContext;

    public GetAccountByIdQueryHandler(ClovanceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<GetAccountByIdResult>> HandleAsync(GetAccountByIdQuery command, CancellationToken cancellationToken)
    {
        var account = await _dbContext
            .Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == AccountId.Create(command.Id), cancellationToken);

        if (account is null)
        {
            return Result<GetAccountByIdResult>.Failure(AppErrors.Accounts.AccountNotFound());
        }

        var balance = await AccountBalanceQueries.GetBalanceAsync(
            _dbContext,
            account,
            AccountBalanceQueries.GetCutoffDate(DateTime.UtcNow),
            cancellationToken);

        return Result<GetAccountByIdResult>.Success(
            new GetAccountByIdResult(account.ToDto(balance)));
    }
}
