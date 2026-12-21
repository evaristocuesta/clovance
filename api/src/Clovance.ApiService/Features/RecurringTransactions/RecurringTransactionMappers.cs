using Clovance.ApiService.Domain.RecurringTransactions;

namespace Clovance.ApiService.Features.RecurringTransactions;

public static class RecurringTransactionMappers
{
    public static RecurringTransactionDto ToDto(this RecurringTransaction rule) =>
        new(
            rule.Id.Value,
            rule.Type,
            rule.Description.Value,
            rule.Amount.Value,
            rule.PrincipalAmount?.Value,
            rule.AccountId.Value,
            rule.ToAccountId?.Value,
            rule.CategoryId?.Value,
            rule.Frequency,
            rule.Interval,
            rule.StartDate,
            rule.EndDate,
            rule.LastGeneratedDate,
            rule.NextOccurrenceDate,
            rule.Status,
            rule.LastErrorCode,
            rule.Xmin);
}
