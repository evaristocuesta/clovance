using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Shared;
using FluentValidation;

namespace Clovance.ApiService.Features.RecurringTransactions.UpdateRecurringTransaction;

public sealed record UpdateRecurringTransactionRequest(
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
    uint Version);

public sealed record UpdateRecurringTransactionCommand(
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
    uint Version);

public sealed record UpdateRecurringTransactionResult(RecurringTransactionDto RecurringTransaction);

public class UpdateRecurringTransactionValidator : AbstractValidator<UpdateRecurringTransactionCommand>
{
    public UpdateRecurringTransactionValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.RecurringTransactions.IdRequired);

        RuleFor(x => x.Type)
            .Must(type => type is TransactionType.Income
                or TransactionType.Expense
                or TransactionType.Transfer
                or TransactionType.LoanPayment)
            .WithErrorCode(ErrorCodes.RecurringTransactions.TypeInvalid);

        RuleFor(x => x.Description)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.Transactions.DescriptionRequired)
            .MaximumLength(250)
            .WithErrorCode(ErrorCodes.Transactions.DescriptionMaxLength);

        RuleFor(x => x.Amount)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.Transactions.AmountRequired)
            .GreaterThan(0)
            .WithErrorCode(ErrorCodes.Transactions.AmountInvalid);

        RuleFor(x => x.PrincipalAmount)
            .NotNull()
            .WithErrorCode(ErrorCodes.Transactions.PrincipalAmountRequired)
            .When(x => x.Type == TransactionType.LoanPayment);

        RuleFor(x => x.PrincipalAmount)
            .Must(principal => principal.HasValue && principal.Value > 0)
            .WithErrorCode(ErrorCodes.Transactions.AmountInvalid)
            .When(x => x.Type == TransactionType.LoanPayment && x.PrincipalAmount.HasValue);

        RuleFor(x => x.PrincipalAmount)
            .Must((command, principal) => !principal.HasValue || principal.Value <= command.Amount)
            .WithErrorCode(ErrorCodes.Transactions.PrincipalAmountMustBeLessThanOrEqualToAmount)
            .When(x => x.Type == TransactionType.LoanPayment);

        RuleFor(x => x.AccountId)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.Accounts.AccountIdRequired);

        RuleFor(x => x.ToAccountId)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.Accounts.AccountIdRequired)
            .When(x => x.Type is TransactionType.Transfer or TransactionType.LoanPayment);

        RuleFor(x => x.ToAccountId)
            .NotEqual(x => x.AccountId)
            .WithErrorCode(ErrorCodes.Transactions.AccountsMustBeDifferent)
            .When(x => (x.Type is TransactionType.Transfer or TransactionType.LoanPayment) && x.ToAccountId.HasValue);

        RuleFor(x => x.Frequency)
            .IsInEnum()
            .WithErrorCode(ErrorCodes.RecurringTransactions.FrequencyInvalid);

        RuleFor(x => x.Interval)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode(ErrorCodes.RecurringTransactions.IntervalInvalid);

        RuleFor(x => x.StartDate)
            .Must(date => date != default)
            .WithErrorCode(ErrorCodes.RecurringTransactions.StartDateRequired);

        RuleFor(x => x)
            .Must(x => !x.EndDate.HasValue || x.EndDate.Value >= x.StartDate)
            .WithErrorCode(ErrorCodes.RecurringTransactions.EndDateBeforeStart);
    }
}
