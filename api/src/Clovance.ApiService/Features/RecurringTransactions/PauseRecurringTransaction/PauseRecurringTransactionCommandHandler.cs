using System.Security.Claims;
using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.RecurringTransactions.PauseRecurringTransaction;

public class PauseRecurringTransactionCommandHandler
    : IHandler<PauseRecurringTransactionCommand, Result<PauseRecurringTransactionResult>>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;

    public PauseRecurringTransactionCommandHandler(
        ClovanceDbContext context,
        IHttpContextAccessor contextAccessor)
    {
        _context = context;
        _contextAccessor = contextAccessor;
    }

    public async Task<Result<PauseRecurringTransactionResult>> HandleAsync(
        PauseRecurringTransactionCommand command,
        CancellationToken cancellationToken)
    {
        var userId = Guid.TryParse(
            _contextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out var parsedUserId)
                ? parsedUserId
                : Guid.Empty;

        if (userId == Guid.Empty)
        {
            return Result<PauseRecurringTransactionResult>.Failure(
                AppErrors.Auth.UserNotAuthenticated());
        }

        var rule = await _context
            .RecurringTransactions
            .FirstOrDefaultAsync(
                candidate => candidate.Id == RecurringTransactionId.Create(command.Id),
                cancellationToken);

        if (rule is null)
        {
            return Result<PauseRecurringTransactionResult>.Failure(
                AppErrors.RecurringTransactions.NotFound());
        }

        if (rule.Status == RecurringTransactionStatus.Completed)
        {
            return Result<PauseRecurringTransactionResult>.Failure(
                AppErrors.RecurringTransactions.CompletedCannotBeChanged());
        }

        rule.Pause(userId);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<PauseRecurringTransactionResult>.Failure(AppErrors.Common.StaleData());
        }

        return Result<PauseRecurringTransactionResult>.Success(
            new PauseRecurringTransactionResult(rule.ToDto()));
    }
}
