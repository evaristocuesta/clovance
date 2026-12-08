using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;

namespace Clovance.ApiService.Features.Transactions;

public static class TransactionMappers
{
    public static TransactionDto ToDto(
        this Transaction transaction,
        string accountName = "",
        string currency = "",
        Category? category = null,
        Category? parentCategory = null)
    {
        var resolvedCategory = category ?? transaction.Category;
        var resolvedParentCategory = parentCategory ?? resolvedCategory?.Parent;

        return new(
            transaction.Id.Value,
            transaction.Date.Value,
            transaction.Description.Value,
            transaction.Amount.Value,
            transaction.PrincipalAmount?.Value,
            transaction.Type,
            transaction.AccountId.Value,
            accountName,
            currency,
            transaction.RelatedTransactionId?.Value,
            resolvedCategory?.Id.Value ?? transaction.CategoryId?.Value,
            resolvedCategory?.Name.Value,
            resolvedCategory?.Color?.Value,
            resolvedParentCategory?.Id.Value ?? resolvedCategory?.ParentId?.Value,
            resolvedParentCategory?.Name.Value,
            transaction.Xmin);
    }
}
