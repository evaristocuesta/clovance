using System.Security.Claims;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Categories.RestoreCategory;

public class RestoreCategoryCommandHandler : IHandler<RestoreCategoryCommand, Result>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;

    public RestoreCategoryCommandHandler(
        ClovanceDbContext context,
        IHttpContextAccessor contextAccessor)
    {
        _context = context;
        _contextAccessor = contextAccessor;
    }

    public async Task<Result> HandleAsync(
        RestoreCategoryCommand command,
        CancellationToken cancellationToken)
    {
        var category = await _context
            .Categories
            .FindAsync(CategoryId.Create(command.Id), cancellationToken);

        if (category is null)
        {
            return Result.Failure(AppErrors.Categories.CategoryNotFound());
        }

        var userId = Guid.TryParse(
            _contextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var parsedUserId) ?
                parsedUserId :
                Guid.Empty;

        if (userId == Guid.Empty)
        {
            return Result.Failure(AppErrors.Auth.UserNotAuthenticated());
        }

        if (!category.IsDeleted)
        {
            return Result.Success();
        }

        if (category.ParentId.HasValue)
        {
            var parentIsArchived = await _context
                .Categories
                .AsNoTracking()
                .AnyAsync(
                    c => c.Id == category.ParentId.Value && c.IsDeleted,
                    cancellationToken);

            if (parentIsArchived)
            {
                return Result.Failure(AppErrors.Categories.ParentArchived());
            }
        }

        category.Unarchive(userId, isParentArchived: false);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
