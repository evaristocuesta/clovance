using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Domain.Transactions;

namespace Clovance.ApiService.Features.RecurringTransactions;

public sealed record RecurringTransactionDto(
    Guid Id,
    TransactionType Type,
    string Description,
    decimal Amount,
    decimal? PrincipalAmount,
    Guid AccountId,
    Guid? ToAccountId,
    Guid? CategoryId,
    RecurringFrequency Frequency,
    int Interval,
    DateOnly StartDate,
    DateOnly? EndDate,
    DateOnly? LastGeneratedDate,
    DateOnly? NextOccurrenceDate,
    RecurringTransactionStatus Status,
    string? LastErrorCode,
    uint Version);
