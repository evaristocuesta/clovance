using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.RecurringTransactions.GetRecurringTransactions;

public class GetRecurringTransactionsEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/", async (
            IHandler<GetRecurringTransactionsQuery, Result<GetRecurringTransactionsResult>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetRecurringTransactionsQuery(), cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value.RecurringTransactions)
                : result.ToProblemResult(httpContext);
        })
        .Produces<IReadOnlyList<RecurringTransactionDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization()
        .WithName("GetRecurringTransactions")
        .WithSummary("Get recurring transactions")
        .WithDescription("Retrieves all recurring transaction rules.");
    }
}
