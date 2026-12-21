namespace Clovance.ApiService.Infrastructure.RecurringTransactions;

public interface IRecurringTransactionProcessor
{
    Task ProcessDueAsync(CancellationToken cancellationToken);

    Task ProcessRuleNowAsync(Guid ruleId, CancellationToken cancellationToken);
}
