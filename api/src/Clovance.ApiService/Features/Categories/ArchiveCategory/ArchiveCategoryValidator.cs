using Clovance.ApiService.Shared;
using FluentValidation;

namespace Clovance.ApiService.Features.Categories.ArchiveCategory;

public class ArchiveCategoryValidator : AbstractValidator<ArchiveCategoryCommand>
{
    public ArchiveCategoryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.Categories.CategoryIdRequired);
    }
}
