using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Transactions.GetTransactions;

public class GetTransactionsQueryHandler : IHandler<GetTransactionsQuery, Result<GetTransactionsPageResponse>>
{
    private readonly ClovanceDbContext _dbContext;
    private readonly ITransactionDescriptionSearch _transactionDescriptionSearch;

    public GetTransactionsQueryHandler(
        ClovanceDbContext dbContext,
        ITransactionDescriptionSearch transactionDescriptionSearch)
    {
        _dbContext = dbContext;
        _transactionDescriptionSearch = transactionDescriptionSearch;
    }

    public async Task<Result<GetTransactionsPageResponse>> HandleAsync(GetTransactionsQuery request, CancellationToken cancellationToken)
    {
        var query = _dbContext.Transactions.AsNoTracking().AsQueryable();

        if (request.DateFrom.HasValue && request.DateTo.HasValue)
        {
            var startDate = TransactionDate.Create(request.DateFrom.Value);
            var endDate = TransactionDate.Create(request.DateTo.Value);
            query = query.Where(t => t.Date >= startDate && t.Date <= endDate);
        }

        if (request.AccountId.HasValue)
        {
            query = query.Where(t => t.AccountId == AccountId.Create(request.AccountId.Value));
        }

        if (!string.IsNullOrWhiteSpace(request.Description))
        {
            var matchingIds = _transactionDescriptionSearch.FindMatchingTransactionIds(request.Description.Trim());
            query = query.Where(transaction => matchingIds.Contains(transaction.Id));
        }

        if (request.CategoryId.HasValue)
        {
            var categoryId = CategoryId.Create(request.CategoryId.Value);

            if (request.IncludeSubcategories)
            {
                var childIds = await _dbContext
                    .Categories
                    .AsNoTracking()
                    .Where(c => c.ParentId == categoryId)
                    .Select(c => c.Id)
                    .ToListAsync(cancellationToken);

                query = query.Where(t =>
                    t.CategoryId == categoryId ||
                    (t.CategoryId.HasValue && childIds.Contains(t.CategoryId.Value)));
            }
            else
            {
                query = query.Where(t => t.CategoryId == categoryId);
            }
        }

        // Stable order: date desc, and as a tiebreaker Id desc (to ensure the cursor is unique)
        query = query.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id);

        if (request.CursorDate.HasValue && request.CursorId.HasValue)
        {
            var cursorDate = TransactionDate.Create(request.CursorDate.Value);
            var cursorId = TransactionId.Create(request.CursorId.Value);
            query = query.Where(t =>
                t.Date < cursorDate ||
                (t.Date == cursorDate && t.Id < cursorId));
        }

        // Request one more to know if there are more pages, without doing a separate Count
        var transactions = await query
            .Take(request.PageSize + 1)
            .Include(t => t.Account)
            .Include(t => t.Category)
                .ThenInclude(c => c!.Parent)
            .ToListAsync(cancellationToken);

        var rows = transactions
            .Select(t => t.ToDto(t.Account.Name.Value, t.Account.Currency.Code))
            .ToList();

        var hasMore = rows.Count > request.PageSize;
        var items = hasMore ? rows.Take(request.PageSize).ToList() : rows;

        DateOnly? nextCursorDate = null;
        Guid? nextCursorId = null;

        if (hasMore)
        {
            var last = items[^1];
            nextCursorDate = last.Date;
            nextCursorId = last.Id;
        }

        var response = new GetTransactionsPageResponse(items, hasMore, nextCursorDate, nextCursorId);

        return Result<GetTransactionsPageResponse>.Success(response);
    }
}
