using Clovance.ApiService.Shared;
using FluentValidation;

namespace Clovance.ApiService.Features.Categories.ReorderCategories;

public class ReorderCategoriesValidator : AbstractValidator<ReorderCategoriesCommand>
{
    public ReorderCategoriesValidator()
    {
        RuleFor(x => x.Items)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.Categories.ReorderItemsRequired);

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Id)
                .NotEmpty()
                .WithErrorCode(ErrorCodes.Categories.ReorderItemIdRequired);

            item.RuleFor(i => i.SortOrder)
                .GreaterThanOrEqualTo(0)
                .WithErrorCode(ErrorCodes.Categories.ReorderSortOrderInvalid);
        });
    }
}
