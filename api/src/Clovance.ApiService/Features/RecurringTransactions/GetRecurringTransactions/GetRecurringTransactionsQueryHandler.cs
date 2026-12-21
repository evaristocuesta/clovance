using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.RecurringTransactions.GetRecurringTransactions;

public class GetRecurringTransactionsQueryHandler
    : IHandler<GetRecurringTransactionsQuery, Result<GetRecurringTransactionsResult>>
{
    private readonly ClovanceDbContext _context;

    public GetRecurringTransactionsQueryHandler(ClovanceDbContext context)
    {
        _context = context;
    }

    public async Task<Result<GetRecurringTransactionsResult>> HandleAsync(
        GetRecurringTransactionsQuery query,
        CancellationToken cancellationToken)
    {
        var rules = await _context
            .RecurringTransactions
            .AsNoTracking()
            .OrderBy(rule => rule.NextOccurrenceDate == null)
            .ThenBy(rule => rule.NextOccurrenceDate)
            .ThenBy(rule => rule.Id)
            .ToListAsync(cancellationToken);

        var dtos = rules.Select(rule => rule.ToDto()).ToList();

        return Result<GetRecurringTransactionsResult>.Success(new GetRecurringTransactionsResult(dtos));
    }
}
