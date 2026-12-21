using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.RecurringTransactions.ResumeRecurringTransaction;

public class ResumeRecurringTransactionEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost("/{id:guid}/resume", async (
            Guid id,
            IHandler<ResumeRecurringTransactionCommand, Result<ResumeRecurringTransactionResult>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new ResumeRecurringTransactionCommand(id),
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
        .WithName("ResumeRecurringTransaction")
        .WithSummary("Resume recurring transaction")
        .WithDescription("Resumes a paused recurring transaction from the first scheduled date on or after today.");
    }
}
