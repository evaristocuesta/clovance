using System.Security.Claims;
using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Features.Transactions;
using Clovance.ApiService.Infrastructure.Database;
using Clovance.ApiService.Infrastructure.RecurringTransactions;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.RecurringTransactions.UpdateRecurringTransaction;

public class UpdateRecurringTransactionCommandHandler
    : IHandler<UpdateRecurringTransactionCommand, Result<UpdateRecurringTransactionResult>>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;
    private readonly RecurringTransactionClock _clock;
    private readonly IRecurringTransactionProcessor _processor;

    public UpdateRecurringTransactionCommandHandler(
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

    public async Task<Result<UpdateRecurringTransactionResult>> HandleAsync(
        UpdateRecurringTransactionCommand command,
        CancellationToken cancellationToken)
    {
        var rule = await _context
            .RecurringTransactions
            .FirstOrDefaultAsync(
                candidate => candidate.Id == RecurringTransactionId.Create(command.Id),
                cancellationToken);

        if (rule is null)
        {
            return Result<UpdateRecurringTransactionResult>.Failure(
                AppErrors.RecurringTransactions.NotFound());
        }

        var userId = Guid.TryParse(
            _contextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out var parsedUserId)
                ? parsedUserId
                : Guid.Empty;

        if (userId == Guid.Empty)
        {
            return Result<UpdateRecurringTransactionResult>.Failure(
                AppErrors.Auth.UserNotAuthenticated());
        }

        var isPaired = RecurringTransactionTemplateNormalizer.IsPaired(command.Type);

        if (isPaired && !command.ToAccountId.HasValue)
        {
            return Result<UpdateRecurringTransactionResult>.Failure(
                AppErrors.Accounts.InvalidAccount());
        }

        var toAccountId = RecurringTransactionTemplateNormalizer.NormalizeToAccountId(
            command.Type,
            command.ToAccountId);
        var principalAmount = RecurringTransactionTemplateNormalizer.NormalizePrincipalAmount(
            command.Type,
            command.PrincipalAmount);
        var categoryId = RecurringTransactionTemplateNormalizer.NormalizeCategoryId(
            command.Type,
            command.CategoryId);

        var templateResult = await TransactionCreation.ValidateRecurringTemplateAsync(
            _context,
            command.Type,
            command.AccountId,
            toAccountId,
            categoryId,
            cancellationToken);

        if (templateResult.IsFailure)
        {
            return Result<UpdateRecurringTransactionResult>.Failure(templateResult.Error!);
        }

        rule.Update(
            command.Type,
            TransactionDescription.Create(command.Description),
            TransactionAmount.Create(command.Amount),
            TransactionPrincipalAmount.Create(principalAmount),
            AccountId.Create(command.AccountId),
            toAccountId.HasValue ? AccountId.Create(toAccountId.Value) : null,
            categoryId.HasValue ? CategoryId.Create(categoryId.Value) : null,
            command.Frequency,
            command.Interval,
            command.StartDate,
            command.EndDate,
            _clock.Today,
            userId);

        _context.Entry(rule).Property(x => x.Xmin).OriginalValue = command.Version;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<UpdateRecurringTransactionResult>.Failure(AppErrors.Common.StaleData());
        }

        await _processor.ProcessRuleNowAsync(rule.Id.Value, cancellationToken);

        var saved = await _context
            .RecurringTransactions
            .AsNoTracking()
            .FirstAsync(candidate => candidate.Id == rule.Id, cancellationToken);

        return Result<UpdateRecurringTransactionResult>.Success(
            new UpdateRecurringTransactionResult(saved.ToDto()));
    }
}
