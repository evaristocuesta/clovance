using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.RecurringTransactions.GetRecurringTransactionById;

public class GetRecurringTransactionByIdQueryHandler
    : IHandler<GetRecurringTransactionByIdQuery, Result<GetRecurringTransactionByIdResult>>
{
    private readonly ClovanceDbContext _context;

    public GetRecurringTransactionByIdQueryHandler(ClovanceDbContext context)
    {
        _context = context;
    }

    public async Task<Result<GetRecurringTransactionByIdResult>> HandleAsync(
        GetRecurringTransactionByIdQuery query,
        CancellationToken cancellationToken)
    {
        var rule = await _context
            .RecurringTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                candidate => candidate.Id == RecurringTransactionId.Create(query.Id),
                cancellationToken);

        if (rule is null)
        {
            return Result<GetRecurringTransactionByIdResult>.Failure(
                AppErrors.RecurringTransactions.NotFound());
        }

        return Result<GetRecurringTransactionByIdResult>.Success(
            new GetRecurringTransactionByIdResult(rule.ToDto()));
    }
}
