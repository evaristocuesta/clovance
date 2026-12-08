using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Categories.GetCategories;

public class GetCategoriesQueryHandler : IHandler<GetCategoriesQuery, Result<GetCategoriesResult>>
{
    private readonly ClovanceDbContext _dbContext;

    public GetCategoriesQueryHandler(ClovanceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<GetCategoriesResult>> HandleAsync(
        GetCategoriesQuery request,
        CancellationToken cancellationToken)
    {
        var query = _dbContext
            .Categories
            .AsNoTracking()
            .Include(c => c.Parent)
            .AsQueryable();

        if (!request.IncludeArchived)
        {
            query = query.Where(c => !c.IsDeleted);
        }

        if (request.Type.HasValue)
        {
            query = query.Where(c => c.Type == request.Type.Value);
        }

        var categories = await query.ToListAsync(cancellationToken);

        var usageCounts = await _dbContext
            .Transactions
            .AsNoTracking()
            .Where(t => t.CategoryId != null)
            .GroupBy(t => t.CategoryId!.Value)
            .Select(group => new { CategoryId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.CategoryId, row => row.Count, cancellationToken);

        var dtos = categories
            .Select(category => category.ToDto(usageCounts.GetValueOrDefault(category.Id)))
            .OrderBy(category => category.Type)
            .ThenBy(category => category.ParentId.HasValue)
            .ThenBy(category => category.SortOrder)
            .ThenBy(category => category.Name)
            .ToList();

        return Result<GetCategoriesResult>.Success(new GetCategoriesResult(dtos));
    }
}
