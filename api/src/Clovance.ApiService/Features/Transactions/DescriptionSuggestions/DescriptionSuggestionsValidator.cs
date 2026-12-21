using Clovance.ApiService.Shared;
using FluentValidation;

namespace Clovance.ApiService.Features.Transactions.DescriptionSuggestions;

public sealed class DescriptionSuggestionsValidator : AbstractValidator<DescriptionSuggestionsQuery>
{
    public DescriptionSuggestionsValidator()
    {
        RuleFor(x => x.Query)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.Transactions.DescriptionQueryTooShort)
            .MinimumLength(2)
            .WithErrorCode(ErrorCodes.Transactions.DescriptionQueryTooShort)
            .MaximumLength(250)
            .WithErrorCode(ErrorCodes.Transactions.DescriptionMaxLength);

        RuleFor(x => x.Limit)
            .InclusiveBetween(1, 20)
            .WithErrorCode(ErrorCodes.Transactions.DescriptionSuggestionsLimitInvalidRange);

        RuleFor(x => x.Type)
            .IsInEnum()
            .When(x => x.Type.HasValue)
            .WithErrorCode(ErrorCodes.Transactions.TypeInvalid);

        RuleFor(x => x.Type)
            .Null()
            .When(x => x.IncludeAllTypes)
            .WithErrorCode(ErrorCodes.Transactions.TypeInvalid);
    }
}
