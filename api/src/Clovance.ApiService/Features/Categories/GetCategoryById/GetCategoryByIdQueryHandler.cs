using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Categories.GetCategoryById;

public class GetCategoryByIdQueryHandler : IHandler<GetCategoryByIdQuery, Result<GetCategoryByIdResult>>
{
    private readonly ClovanceDbContext _dbContext;

    public GetCategoryByIdQueryHandler(ClovanceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<GetCategoryByIdResult>> HandleAsync(
        GetCategoryByIdQuery request,
        CancellationToken cancellationToken)
    {
        var category = await _dbContext
            .Categories
            .AsNoTracking()
            .Include(c => c.Parent)
            .FirstOrDefaultAsync(c => c.Id == CategoryId.Create(request.Id), cancellationToken);

        if (category is null)
        {
            return Result<GetCategoryByIdResult>.Failure(AppErrors.Categories.CategoryNotFound());
        }

        var usageCount = await _dbContext
            .Transactions
            .AsNoTracking()
            .CountAsync(t => t.CategoryId == category.Id, cancellationToken);

        return Result<GetCategoryByIdResult>.Success(
            new GetCategoryByIdResult(category.ToDto(usageCount)));
    }
}
