using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Shared;
using FluentValidation;

namespace Clovance.ApiService.Features.Categories.UpdateCategory;

public class UpdateCategoryValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.Categories.CategoryIdRequired);

        RuleFor(x => x.Name)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.Categories.CategoryNameRequired)
            .MaximumLength(CategoryName.MaxLength)
            .WithErrorCode(ErrorCodes.Categories.CategoryNameMaxLength);

        RuleFor(x => x.Color)
            .Length(CategoryColor.MaxLength)
            .WithErrorCode(ErrorCodes.Categories.CategoryColorInvalid)
            .Matches("^#[0-9A-Fa-f]{6}$")
            .WithErrorCode(ErrorCodes.Categories.CategoryColorInvalid)
            .When(x => !string.IsNullOrWhiteSpace(x.Color));
    }
}
