using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Categories;

/// <summary>
/// Seeds the starter category tree for databases that already have users but no categories:
/// installs that upgrade from a version without categories. Fresh installs have no users yet,
/// so their tree is created by the setup handler in the language of the setup request. Rows
/// are only added when the table is completely empty; archiving keeps rows, so a household
/// that archives every category is not re-seeded on the next restart.
/// </summary>
public static class DefaultCategoryBackfill
{
    public static async Task SeedAsync(
        ClovanceDbContext dbContext,
        string language,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        var createdBy = await dbContext
            .Users
            .OrderBy(user => user.Id)
            .Select(user => (Guid?)user.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (!createdBy.HasValue)
        {
            return;
        }

        var categories = CategorySeedData.Create(language, createdBy.Value);

        await dbContext.Categories.AddRangeAsync(categories, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
