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

namespace Clovance.ApiService.Features.RecurringTransactions.CreateRecurringTransaction;

public class CreateRecurringTransactionCommandHandler
    : IHandler<CreateRecurringTransactionCommand, Result<CreateRecurringTransactionResult>>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;
    private readonly RecurringTransactionClock _clock;
    private readonly IRecurringTransactionProcessor _processor;

    public CreateRecurringTransactionCommandHandler(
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

    public async Task<Result<CreateRecurringTransactionResult>> HandleAsync(
        CreateRecurringTransactionCommand command,
        CancellationToken cancellationToken)
    {
        var userId = Guid.TryParse(
            _contextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out var parsedUserId)
                ? parsedUserId
                : Guid.Empty;

        if (userId == Guid.Empty)
        {
            return Result<CreateRecurringTransactionResult>.Failure(
                AppErrors.Auth.UserNotAuthenticated());
        }

        var isPaired = RecurringTransactionTemplateNormalizer.IsPaired(command.Type);

        if (isPaired && !command.ToAccountId.HasValue)
        {
            return Result<CreateRecurringTransactionResult>.Failure(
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
            return Result<CreateRecurringTransactionResult>.Failure(templateResult.Error!);
        }

        var rule = RecurringTransaction.Create(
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

        _context.RecurringTransactions.Add(rule);
        await _context.SaveChangesAsync(cancellationToken);

        await _processor.ProcessRuleNowAsync(rule.Id.Value, cancellationToken);

        var saved = await _context
            .RecurringTransactions
            .AsNoTracking()
            .FirstAsync(candidate => candidate.Id == rule.Id, cancellationToken);

        return Result<CreateRecurringTransactionResult>.Success(
            new CreateRecurringTransactionResult(saved.ToDto()));
    }
}
