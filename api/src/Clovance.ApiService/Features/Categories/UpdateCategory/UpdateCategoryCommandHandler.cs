using System.Security.Claims;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Categories.UpdateCategory;

public class UpdateCategoryCommandHandler : IHandler<UpdateCategoryCommand, Result<UpdateCategoryResult>>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;

    public UpdateCategoryCommandHandler(
        ClovanceDbContext context,
        IHttpContextAccessor contextAccessor)
    {
        _context = context;
        _contextAccessor = contextAccessor;
    }

    public async Task<Result<UpdateCategoryResult>> HandleAsync(
        UpdateCategoryCommand command,
        CancellationToken cancellationToken)
    {
        var category = await _context
            .Categories
            .FindAsync(CategoryId.Create(command.Id), cancellationToken);

        if (category is null)
        {
            return Result<UpdateCategoryResult>.Failure(AppErrors.Categories.CategoryNotFound());
        }

        var userId = Guid.TryParse(
            _contextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var parsedUserId) ?
                parsedUserId :
                Guid.Empty;

        if (userId == Guid.Empty)
        {
            return Result<UpdateCategoryResult>.Failure(AppErrors.Auth.UserNotAuthenticated());
        }

        if (category.IsDeleted)
        {
            return Result<UpdateCategoryResult>.Failure(AppErrors.Categories.Archived());
        }

        Category? parent = null;

        if (command.ParentId.HasValue)
        {
            if (command.ParentId.Value == command.Id)
            {
                return Result<UpdateCategoryResult>.Failure(AppErrors.Categories.MaxDepthExceeded());
            }

            parent = await _context
                .Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == CategoryId.Create(command.ParentId.Value), cancellationToken);

            if (parent is null)
            {
                return Result<UpdateCategoryResult>.Failure(AppErrors.Categories.ParentNotFound());
            }

            if (parent.IsDeleted)
            {
                return Result<UpdateCategoryResult>.Failure(AppErrors.Categories.Archived());
            }

            if (parent.Type != category.Type)
            {
                return Result<UpdateCategoryResult>.Failure(AppErrors.Categories.ParentTypeMismatch());
            }

            if (parent.ParentId is not null)
            {
                return Result<UpdateCategoryResult>.Failure(AppErrors.Categories.MaxDepthExceeded());
            }

            var hasActiveChildren = await _context
                .Categories
                .AsNoTracking()
                .AnyAsync(
                    c => !c.IsDeleted && c.ParentId == category.Id,
                    cancellationToken);

            if (hasActiveChildren)
            {
                return Result<UpdateCategoryResult>.Failure(AppErrors.Categories.MaxDepthExceeded());
            }
        }

        var name = command.Name.Trim();
        var parentId = command.ParentId.HasValue ? CategoryId.Create(command.ParentId.Value) : (CategoryId?)null;

        var siblingNames = await _context
            .Categories
            .AsNoTracking()
            .Where(
                c => !c.IsDeleted
                    && c.Id != category.Id
                    && c.Type == category.Type
                    && c.ParentId == parentId)
            .Select(c => c.Name.Value)
            .ToListAsync(cancellationToken);

        if (siblingNames.Any(siblingName => string.Equals(siblingName, name, StringComparison.OrdinalIgnoreCase)))
        {
            return Result<UpdateCategoryResult>.Failure(AppErrors.Categories.NameDuplicate());
        }

        category.Update(
            CategoryName.Create(name),
            parent,
            string.IsNullOrWhiteSpace(command.Color) ? null : CategoryColor.Create(command.Color),
            userId);

        // The client states the version it based its edit on. If the row changed since then
        // the UPDATE matches no rows and EF throws, which is turned into a 409 instead of
        // silently overwriting the concurrent change.
        _context.Entry(category).Property(x => x.Xmin).OriginalValue = command.Version;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<UpdateCategoryResult>.Failure(AppErrors.Common.StaleData());
        }

        var usageCount = await _context
            .Transactions
            .AsNoTracking()
            .CountAsync(t => t.CategoryId == category.Id, cancellationToken);

        return Result<UpdateCategoryResult>.Success(
            new UpdateCategoryResult(
                category.ToDto(usageCount) with { ParentName = parent?.Name.Value }));
    }
}
