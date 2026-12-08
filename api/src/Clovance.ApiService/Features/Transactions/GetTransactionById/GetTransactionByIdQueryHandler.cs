using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Transactions.GetTransactionById;

public class GetTransactionByIdQueryHandler : IHandler<GetTransactionByIdQuery, Result<GetTransactionByIdResult>>
{
    private readonly ClovanceDbContext _dbContext;
    
    public GetTransactionByIdQueryHandler(ClovanceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<GetTransactionByIdResult>> HandleAsync(GetTransactionByIdQuery command, CancellationToken cancellationToken)
    {
        var transaction = await _dbContext
            .Transactions
            .AsNoTracking()
            .Include(t => t.Account)
            .Include(t => t.Category)
                .ThenInclude(c => c!.Parent)
            .FirstOrDefaultAsync(t => t.Id == TransactionId.Create(command.Id), cancellationToken);

        if (transaction is null)
        {
            return Result<GetTransactionByIdResult>.Failure(AppErrors.Transactions.TransactionNotFound());
        }

        var transactionDto = transaction.ToDto(
            transaction.Account.Name.Value,
            transaction.Account.Currency.Code);

        return Result<GetTransactionByIdResult>.Success(new GetTransactionByIdResult(transactionDto));
    }
}
