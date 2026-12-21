using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.RecurringTransactions.GetRecurringTransactionById;

public class GetRecurringTransactionByIdEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/{id:guid}", async (
            Guid id,
            IHandler<GetRecurringTransactionByIdQuery, Result<GetRecurringTransactionByIdResult>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new GetRecurringTransactionByIdQuery(id),
                cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value.RecurringTransaction)
                : result.ToProblemResult(httpContext);
        })
        .Produces<RecurringTransactionDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization()
        .WithName("GetRecurringTransactionById")
        .WithSummary("Get recurring transaction by ID")
        .WithDescription("Retrieves a recurring transaction rule by its unique identifier.");
    }
}
