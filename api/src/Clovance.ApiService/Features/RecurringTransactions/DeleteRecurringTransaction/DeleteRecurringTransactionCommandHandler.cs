using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.RecurringTransactions.DeleteRecurringTransaction;

public class DeleteRecurringTransactionCommandHandler
    : IHandler<DeleteRecurringTransactionCommand, Result>
{
    private readonly ClovanceDbContext _context;

    public DeleteRecurringTransactionCommandHandler(ClovanceDbContext context)
    {
        _context = context;
    }

    public async Task<Result> HandleAsync(
        DeleteRecurringTransactionCommand command,
        CancellationToken cancellationToken)
    {
        var rule = await _context
            .RecurringTransactions
            .FirstOrDefaultAsync(
                candidate => candidate.Id == RecurringTransactionId.Create(command.Id),
                cancellationToken);

        if (rule is null)
        {
            return Result.Failure(AppErrors.RecurringTransactions.NotFound());
        }

        _context.RecurringTransactions.Remove(rule);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
