using Clovance.ApiService.Shared;
using FluentValidation;

namespace Clovance.ApiService.Features.Categories.RestoreCategory;

public class RestoreCategoryValidator : AbstractValidator<RestoreCategoryCommand>
{
    public RestoreCategoryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.Categories.CategoryIdRequired);
    }
}
