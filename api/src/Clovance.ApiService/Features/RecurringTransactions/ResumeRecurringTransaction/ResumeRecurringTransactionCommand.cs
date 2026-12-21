using Clovance.ApiService.Shared;
using FluentValidation;

namespace Clovance.ApiService.Features.RecurringTransactions.ResumeRecurringTransaction;

public sealed record ResumeRecurringTransactionCommand(Guid Id);

public sealed record ResumeRecurringTransactionResult(RecurringTransactionDto RecurringTransaction);

public class ResumeRecurringTransactionValidator : AbstractValidator<ResumeRecurringTransactionCommand>
{
    public ResumeRecurringTransactionValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.RecurringTransactions.IdRequired);
    }
}
