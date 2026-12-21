using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.RecurringTransactions.UpdateRecurringTransaction;

public class UpdateRecurringTransactionEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPut("/{id:guid}", async (
            Guid id,
            UpdateRecurringTransactionRequest request,
            IHandler<UpdateRecurringTransactionCommand, Result<UpdateRecurringTransactionResult>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var command = new UpdateRecurringTransactionCommand(
                id,
                request.Type,
                request.Description,
                request.Amount,
                request.PrincipalAmount,
                request.AccountId,
                request.ToAccountId,
                request.CategoryId,
                request.Frequency,
                request.Interval,
                request.StartDate,
                request.EndDate,
                request.Version);

            var result = await handler.HandleAsync(command, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value.RecurringTransaction)
                : result.ToProblemResult(httpContext);
        })
        .Produces<RecurringTransactionDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization()
        .WithName("UpdateRecurringTransaction")
        .WithSummary("Update recurring transaction")
        .WithDescription("Updates a recurring transaction rule, affecting only future occurrences.");
    }
}
