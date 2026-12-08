using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Transactions;

internal static class CategoryAssignment
{
    /// <summary>
    /// Loads a category that is about to be assigned to a transaction and enforces the rules
    /// shared by every write slice: it must exist, be active, and match the transaction type.
    /// A null id means "uncategorized" and is always valid.
    /// </summary>
    public static async Task<Result<Category?>> ResolveAsync(
        ClovanceDbContext context,
        Guid? categoryId,
        CategoryType requiredType,
        CancellationToken cancellationToken)
    {
        if (!categoryId.HasValue)
        {
            return Result<Category?>.Success(null);
        }

        var category = await context
            .Categories
            .AsNoTracking()
            .Include(c => c.Parent)
            .FirstOrDefaultAsync(c => c.Id == CategoryId.Create(categoryId.Value), cancellationToken);

        if (category is null)
        {
            return Result<Category?>.Failure(AppErrors.Categories.CategoryNotFound());
        }

        if (category.IsDeleted)
        {
            return Result<Category?>.Failure(AppErrors.Categories.Archived());
        }

        if (category.Type != requiredType)
        {
            return Result<Category?>.Failure(AppErrors.Categories.TypeMismatch());
        }

        return Result<Category?>.Success(category);
    }
}
