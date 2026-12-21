using System.Security.Claims;
using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Clovance.ApiService.Infrastructure.RecurringTransactions;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.RecurringTransactions.ResumeRecurringTransaction;

public class ResumeRecurringTransactionCommandHandler
    : IHandler<ResumeRecurringTransactionCommand, Result<ResumeRecurringTransactionResult>>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;
    private readonly RecurringTransactionClock _clock;
    private readonly IRecurringTransactionProcessor _processor;

    public ResumeRecurringTransactionCommandHandler(
        ClovanceDbContext context,
        IHttpContextAccessor contextAccessor,
        RecurringTransactionClock clock,
        IRecurringTransactionProcessor processor)
    {
        _context = context;
        _contextAccessor = contextAccessor;
        _clock = clock;
        _processor = processor;
    }

    public async Task<Result<ResumeRecurringTransactionResult>> HandleAsync(
        ResumeRecurringTransactionCommand command,
        CancellationToken cancellationToken)
    {
        var userId = Guid.TryParse(
            _contextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out var parsedUserId)
                ? parsedUserId
                : Guid.Empty;

        if (userId == Guid.Empty)
        {
            return Result<ResumeRecurringTransactionResult>.Failure(
                AppErrors.Auth.UserNotAuthenticated());
        }

        var rule = await _context
            .RecurringTransactions
            .FirstOrDefaultAsync(
                candidate => candidate.Id == RecurringTransactionId.Create(command.Id),
                cancellationToken);

        if (rule is null)
        {
            return Result<ResumeRecurringTransactionResult>.Failure(
                AppErrors.RecurringTransactions.NotFound());
        }

        if (rule.Status == RecurringTransactionStatus.Completed)
        {
            return Result<ResumeRecurringTransactionResult>.Failure(
                AppErrors.RecurringTransactions.CompletedCannotBeChanged());
        }

        rule.Resume(_clock.Today, userId);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<ResumeRecurringTransactionResult>.Failure(AppErrors.Common.StaleData());
        }

        await _processor.ProcessRuleNowAsync(rule.Id.Value, cancellationToken);

        var saved = await _context
            .RecurringTransactions
            .AsNoTracking()
            .FirstAsync(candidate => candidate.Id == rule.Id, cancellationToken);

        return Result<ResumeRecurringTransactionResult>.Success(
            new ResumeRecurringTransactionResult(saved.ToDto()));
    }
}
