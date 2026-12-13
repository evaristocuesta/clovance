using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Shared;
using FluentValidation;

namespace Clovance.ApiService.Features.Summary.GetCategoryBreakdown;

public class GetCategoryBreakdownValidator : AbstractValidator<GetCategoryBreakdownQuery>
{
    public GetCategoryBreakdownValidator()
    {
        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .When(x => x.Month.HasValue)
            .WithErrorCode(ErrorCodes.Transactions.MonthInvalidRange);

        RuleFor(x => x.Currency)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.Accounts.AccountCurrencyInvalid)
            .Must(CurrencyValidator.IsValid)
            .WithErrorCode(ErrorCodes.Accounts.AccountCurrencyInvalid);

        RuleFor(x => x.Type)
            .Must(IsIncomeOrExpense)
            .WithErrorCode(ErrorCodes.Categories.CategoryTypeInvalid);
    }

    private static bool IsIncomeOrExpense(string? type)
    {
        return string.IsNullOrWhiteSpace(type) ||
            string.Equals(type, "Income", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(type, "Expense", StringComparison.OrdinalIgnoreCase);
    }
}
