namespace Clovance.ApiService.Features.RecurringTransactions.GetRecurringTransactions;

public sealed record GetRecurringTransactionsQuery();

public sealed record GetRecurringTransactionsResult(IReadOnlyList<RecurringTransactionDto> RecurringTransactions);
