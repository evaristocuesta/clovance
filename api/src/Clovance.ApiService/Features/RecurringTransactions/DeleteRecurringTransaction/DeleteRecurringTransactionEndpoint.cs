using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.RecurringTransactions.DeleteRecurringTransaction;

public class DeleteRecurringTransactionEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapDelete("/{id:guid}", async (
            Guid id,
            IHandler<DeleteRecurringTransactionCommand, Result> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new DeleteRecurringTransactionCommand(id),
                cancellationToken);

            return result.IsSuccess ? Results.NoContent() : result.ToProblemResult(httpContext);
        })
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization()
        .WithName("DeleteRecurringTransaction")
        .WithSummary("Delete recurring transaction")
        .WithDescription("Deletes a recurring transaction rule. Transactions already generated are kept.");
    }
}
