using System.Security.Claims;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Categories.ReorderCategories;

public class ReorderCategoriesCommandHandler : IHandler<ReorderCategoriesCommand, Result>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;

    public ReorderCategoriesCommandHandler(
        ClovanceDbContext context,
        IHttpContextAccessor contextAccessor)
    {
        _context = context;
        _contextAccessor = contextAccessor;
    }

    public async Task<Result> HandleAsync(
        ReorderCategoriesCommand command,
        CancellationToken cancellationToken)
    {
        var userId = Guid.TryParse(
            _contextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var parsedUserId) ?
                parsedUserId :
                Guid.Empty;

        if (userId == Guid.Empty)
        {
            return Result.Failure(AppErrors.Auth.UserNotAuthenticated());
        }

        var ids = command.Items
            .Select(item => CategoryId.Create(item.Id))
            .ToArray();

        var categories = await _context
            .Categories
            .Where(c => ids.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, cancellationToken);

        foreach (var item in command.Items)
        {
            if (!categories.TryGetValue(CategoryId.Create(item.Id), out var category))
            {
                return Result.Failure(AppErrors.Categories.CategoryNotFound());
            }

            category.ChangeSortOrder(item.SortOrder, userId);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
