using Clovance.ApiService.Shared;
using FluentValidation;

namespace Clovance.ApiService.Features.RecurringTransactions.GetRecurringTransactionById;

public sealed record GetRecurringTransactionByIdQuery(Guid Id);

public sealed record GetRecurringTransactionByIdResult(RecurringTransactionDto RecurringTransaction);

public class GetRecurringTransactionByIdValidator : AbstractValidator<GetRecurringTransactionByIdQuery>
{
    public GetRecurringTransactionByIdValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.RecurringTransactions.IdRequired);
    }
}
