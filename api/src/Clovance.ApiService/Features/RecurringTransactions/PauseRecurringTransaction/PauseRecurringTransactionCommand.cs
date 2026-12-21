using Clovance.ApiService.Shared;
using FluentValidation;

namespace Clovance.ApiService.Features.RecurringTransactions.PauseRecurringTransaction;

public sealed record PauseRecurringTransactionCommand(Guid Id);

public sealed record PauseRecurringTransactionResult(RecurringTransactionDto RecurringTransaction);

public class PauseRecurringTransactionValidator : AbstractValidator<PauseRecurringTransactionCommand>
{
    public PauseRecurringTransactionValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.RecurringTransactions.IdRequired);
    }
}
