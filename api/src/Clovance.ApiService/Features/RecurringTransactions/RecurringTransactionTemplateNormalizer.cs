using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Domain.Transactions;

namespace Clovance.ApiService.Features.RecurringTransactions;

internal static class RecurringTransactionTemplateNormalizer
{
    public static bool IsPaired(TransactionType type) =>
        type is TransactionType.Transfer or TransactionType.LoanPayment;

    public static Guid? NormalizeToAccountId(TransactionType type, Guid? toAccountId) =>
        IsPaired(type) ? toAccountId : null;

    public static decimal? NormalizePrincipalAmount(TransactionType type, decimal? principalAmount) =>
        type == TransactionType.LoanPayment ? principalAmount : null;

    public static Guid? NormalizeCategoryId(TransactionType type, Guid? categoryId) =>
        type == TransactionType.Transfer ? null : categoryId;
}
