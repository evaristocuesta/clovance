using Clovance.ApiService.Shared;
using FluentValidation;

namespace Clovance.ApiService.Features.RecurringTransactions.DeleteRecurringTransaction;

public sealed record DeleteRecurringTransactionCommand(Guid Id);

public class DeleteRecurringTransactionValidator : AbstractValidator<DeleteRecurringTransactionCommand>
{
    public DeleteRecurringTransactionValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.RecurringTransactions.IdRequired);
    }
}
