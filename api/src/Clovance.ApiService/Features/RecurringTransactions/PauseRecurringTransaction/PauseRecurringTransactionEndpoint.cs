using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.RecurringTransactions.PauseRecurringTransaction;

public class PauseRecurringTransactionEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost("/{id:guid}/pause", async (
            Guid id,
            IHandler<PauseRecurringTransactionCommand, Result<PauseRecurringTransactionResult>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new PauseRecurringTransactionCommand(id),
                cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value.RecurringTransaction)
                : result.ToProblemResult(httpContext);
        })
        .Produces<RecurringTransactionDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization()
        .WithName("PauseRecurringTransaction")
        .WithSummary("Pause recurring transaction")
        .WithDescription("Pauses a recurring transaction rule and skips occurrences until it is resumed.");
    }
}
