using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Features.Transactions;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Clovance.ApiService.Infrastructure.RecurringTransactions;

public sealed class RecurringTransactionProcessor : IRecurringTransactionProcessor
{
    private readonly IDbContextFactory<ClovanceDbContext> _dbContextFactory;
    private readonly RecurringTransactionsOptions _options;
    private readonly RecurringTransactionClock _clock;
    private readonly ILogger<RecurringTransactionProcessor> _logger;

    public RecurringTransactionProcessor(
        IDbContextFactory<ClovanceDbContext> dbContextFactory,
        IOptions<RecurringTransactionsOptions> options,
        RecurringTransactionClock clock,
        ILogger<RecurringTransactionProcessor> logger)
    {
        _dbContextFactory = dbContextFactory;
        _options = options.Value;
        _clock = clock;
        _logger = logger;
    }

    public async Task ProcessDueAsync(CancellationToken cancellationToken)
    {
        var today = _clock.Today;

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var dueRuleIds = await dbContext
            .RecurringTransactions
            .AsNoTracking()
            .Where(rule =>
                rule.Status == RecurringTransactionStatus.Active
                && rule.NextOccurrenceDate != null
                && rule.NextOccurrenceDate <= today)
            .OrderBy(rule => rule.NextOccurrenceDate)
            .ThenBy(rule => rule.Description)
            .Select(rule => rule.Id.Value)
            .ToListAsync(cancellationToken);

        foreach (var ruleId in dueRuleIds)
        {
            await ProcessRuleSafelyAsync(ruleId, cancellationToken);
        }
    }

    public Task ProcessRuleNowAsync(Guid ruleId, CancellationToken cancellationToken) =>
        ProcessRuleSafelyAsync(ruleId, cancellationToken);

    private async Task ProcessRuleSafelyAsync(Guid ruleId, CancellationToken cancellationToken)
    {
        try
        {
            await ProcessRuleAsync(ruleId, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unexpected error while processing recurring transaction {RecurringTransactionId}.",
                ruleId);
        }
    }

    private async Task ProcessRuleAsync(Guid ruleId, CancellationToken cancellationToken)
    {
        var maxOccurrences = Math.Max(1, _options.MaxOccurrencesPerRulePerRun);

        for (var processedCount = 0; processedCount < maxOccurrences; processedCount++)
        {
            var today = _clock.Today;

            await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            // Skip rules another instance is currently processing. The lock is held until the
            // occurrence, its transactions and the advanced schedule commit together.
            var lockedIds = await dbContext.Database
                .SqlQuery<Guid>($"""
                    SELECT id AS "Value"
                    FROM recurring_transactions
                    WHERE id = {ruleId}
                      AND status = 'Active'
                      AND next_occurrence_date IS NOT NULL
                      AND next_occurrence_date <= {today}
                    FOR UPDATE SKIP LOCKED
                    """)
                .ToListAsync(cancellationToken);

            if (lockedIds.Count == 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                return;
            }

            var rule = await dbContext
                .RecurringTransactions
                .FirstOrDefaultAsync(
                    candidate => candidate.Id == RecurringTransactionId.Create(ruleId),
                    cancellationToken);

            if (rule is null
                || rule.Status != RecurringTransactionStatus.Active
                || rule.NextOccurrenceDate is not DateOnly occurrenceDate
                || occurrenceDate > today)
            {
                await transaction.RollbackAsync(cancellationToken);
                return;
            }

            if (rule.CreatedBy is not Guid userId || userId == Guid.Empty)
            {
                _logger.LogError(
                    "Recurring transaction {RecurringTransactionId} has no creator to attribute generated transactions to.",
                    ruleId);
                await transaction.RollbackAsync(cancellationToken);
                return;
            }

            var failure = await GenerateOccurrenceAsync(
                dbContext,
                rule,
                occurrenceDate,
                userId,
                cancellationToken);

            if (failure is not null)
            {
                rule.MarkNeedsAttention(failure.Error!.Code, userId);
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                _logger.LogWarning(
                    "Recurring transaction {RecurringTransactionId} needs attention: {ErrorCode}.",
                    ruleId,
                    failure.Error.Code);
                return;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
    }

    private static async Task<Result?> GenerateOccurrenceAsync(
        ClovanceDbContext dbContext,
        RecurringTransaction rule,
        DateOnly occurrenceDate,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var accountId = rule.AccountId.Value;
        var toAccountId = rule.ToAccountId is { } destination ? destination.Value : Guid.Empty;

        switch (rule.Type)
        {
            case TransactionType.Income:
            case TransactionType.Expense:
            {
                var signedAmount = rule.Type == TransactionType.Expense
                    ? -rule.Amount.Value
                    : rule.Amount.Value;

                var creation = await TransactionCreation.CreateSingleAsync(
                    dbContext,
                    rule.Type,
                    signedAmount,
                    rule.Description.Value,
                    accountId,
                    rule.CategoryId?.Value,
                    occurrenceDate,
                    userId,
                    cancellationToken);

                if (creation.IsFailure)
                {
                    return Result.Failure(creation.Error!);
                }

                dbContext.Transactions.Add(creation.Value.Transaction);
                rule.RecordGeneration(occurrenceDate, userId);
                return null;
            }

            case TransactionType.Transfer:
            {
                var creation = await TransactionCreation.CreateTransferAsync(
                    dbContext,
                    rule.Amount.Value,
                    rule.Description.Value,
                    accountId,
                    toAccountId,
                    occurrenceDate,
                    userId,
                    cancellationToken);

                if (creation.IsFailure)
                {
                    return Result.Failure(creation.Error!);
                }

                var transfer = creation.Value;

                dbContext.Transactions.AddRange([transfer.From, transfer.To]);
                await dbContext.SaveChangesAsync(cancellationToken);

                transfer.From.ChangeRelatedTransactionId(transfer.To.Id);
                transfer.To.ChangeRelatedTransactionId(transfer.From.Id);
                rule.RecordGeneration(occurrenceDate, userId);
                return null;
            }

            case TransactionType.LoanPayment:
            {
                var creation = await TransactionCreation.CreateLoanPaymentAsync(
                    dbContext,
                    rule.Amount.Value,
                    rule.PrincipalAmount?.Value ?? 0m,
                    rule.Description.Value,
                    accountId,
                    toAccountId,
                    rule.CategoryId?.Value,
                    occurrenceDate,
                    userId,
                    cancellationToken);

                if (creation.IsFailure)
                {
                    return Result.Failure(creation.Error!);
                }

                var loanPayment = creation.Value.Payment;

                dbContext.Transactions.AddRange([loanPayment.From, loanPayment.To]);
                await dbContext.SaveChangesAsync(cancellationToken);

                loanPayment.From.ChangeRelatedTransactionId(loanPayment.To.Id);
                loanPayment.To.ChangeRelatedTransactionId(loanPayment.From.Id);
                rule.RecordGeneration(occurrenceDate, userId);
                return null;
            }

            default:
                return Result.Failure(AppErrors.Transactions.TypeInvalid());
        }
    }
}
