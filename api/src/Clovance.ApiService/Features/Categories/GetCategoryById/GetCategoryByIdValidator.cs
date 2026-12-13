using Clovance.ApiService.Shared;
using FluentValidation;

namespace Clovance.ApiService.Features.Categories.GetCategoryById;

public class GetCategoryByIdValidator : AbstractValidator<GetCategoryByIdQuery>
{
    public GetCategoryByIdValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.Categories.CategoryIdRequired);
    }
}
