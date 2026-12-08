using System.Security.Claims;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Categories.CreateCategory;

public class CreateCategoryCommandHandler : IHandler<CreateCategoryCommand, Result<CreateCategoryResult>>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;

    public CreateCategoryCommandHandler(
        ClovanceDbContext context,
        IHttpContextAccessor contextAccessor)
    {
        _context = context;
        _contextAccessor = contextAccessor;
    }

    public async Task<Result<CreateCategoryResult>> HandleAsync(
        CreateCategoryCommand command,
        CancellationToken cancellationToken)
    {
        var userId = Guid.TryParse(
            _contextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var parsedUserId) ?
                parsedUserId :
                Guid.Empty;

        if (userId == Guid.Empty)
        {
            return Result<CreateCategoryResult>.Failure(AppErrors.Auth.UserNotAuthenticated());
        }

        Category? parent = null;

        if (command.ParentId.HasValue)
        {
            parent = await _context
                .Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == CategoryId.Create(command.ParentId.Value), cancellationToken);

            if (parent is null)
            {
                return Result<CreateCategoryResult>.Failure(AppErrors.Categories.ParentNotFound());
            }

            if (parent.IsDeleted)
            {
                return Result<CreateCategoryResult>.Failure(AppErrors.Categories.Archived());
            }

            if (parent.Type != command.Type)
            {
                return Result<CreateCategoryResult>.Failure(AppErrors.Categories.ParentTypeMismatch());
            }

            if (parent.ParentId is not null)
            {
                return Result<CreateCategoryResult>.Failure(AppErrors.Categories.MaxDepthExceeded());
            }
        }

        var name = command.Name.Trim();
        var parentId = command.ParentId.HasValue ? CategoryId.Create(command.ParentId.Value) : (CategoryId?)null;

        // The value-object access cannot be combined with ToLower() in SQL, so the sibling
        // names are read once and compared in memory. A category list is small and this also
        // gives the next sort order without a second round trip.
        var siblings = await _context
            .Categories
            .AsNoTracking()
            .Where(c => !c.IsDeleted && c.Type == command.Type && c.ParentId == parentId)
            .Select(c => new { c.Name.Value, c.SortOrder })
            .ToListAsync(cancellationToken);

        if (siblings.Any(sibling => string.Equals(sibling.Value, name, StringComparison.OrdinalIgnoreCase)))
        {
            return Result<CreateCategoryResult>.Failure(AppErrors.Categories.NameDuplicate());
        }

        var nextSortOrder = siblings.Count == 0
            ? 0
            : siblings.Max(sibling => sibling.SortOrder) + 1;

        var category = Category.Create(
            CategoryName.Create(name),
            command.Type,
            parent,
            string.IsNullOrWhiteSpace(command.Color) ? null : CategoryColor.Create(command.Color),
            nextSortOrder,
            userId);

        await _context.Categories.AddAsync(category, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<CreateCategoryResult>.Success(
            new CreateCategoryResult(category.ToDto() with { ParentName = parent?.Name.Value }));
    }
}
