using System.Security.Claims;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Categories.ArchiveCategory;

public class ArchiveCategoryCommandHandler : IHandler<ArchiveCategoryCommand, Result>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;

    public ArchiveCategoryCommandHandler(
        ClovanceDbContext context,
        IHttpContextAccessor contextAccessor)
    {
        _context = context;
        _contextAccessor = contextAccessor;
    }

    public async Task<Result> HandleAsync(
        ArchiveCategoryCommand command,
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

        if (category.IsDeleted)
        {
            return Result.Success();
        }

        var hasActiveChildren = await _context
            .Categories
            .AsNoTracking()
            .AnyAsync(
                c => !c.IsDeleted && c.ParentId == category.Id,
                cancellationToken);

        if (hasActiveChildren)
        {
            return Result.Failure(AppErrors.Categories.HasChildren());
        }

        var usageCount = await _context
            .Transactions
            .AsNoTracking()
            .CountAsync(t => t.CategoryId == category.Id, cancellationToken);

        if (usageCount > 0 && !command.ReassignTo.HasValue)
        {
            return Result.Failure(AppErrors.Categories.InUse());
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        if (usageCount > 0 && command.ReassignTo.HasValue)
        {
            if (command.ReassignTo.Value == command.Id)
            {
                return Result.Failure(AppErrors.Categories.InUse());
            }

            var target = await _context
                .Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    c => c.Id == CategoryId.Create(command.ReassignTo.Value),
                    cancellationToken);

            if (target is null)
            {
                return Result.Failure(AppErrors.Categories.CategoryNotFound());
            }

            if (target.IsDeleted)
            {
                return Result.Failure(AppErrors.Categories.Archived());
            }

            if (target.Type != category.Type)
            {
                return Result.Failure(AppErrors.Categories.TypeMismatch());
            }

            var transactionsToReassign = await _context
                .Transactions
                .Where(t => t.CategoryId == category.Id)
                .ToListAsync(cancellationToken);

            foreach (var transactionToReassign in transactionsToReassign)
            {
                transactionToReassign.ChangeCategory(target.Id, userId);
            }
        }

        category.Archive(userId, hasActiveChildren: false);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
