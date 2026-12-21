using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.RecurringTransactions.CreateRecurringTransaction;

public class CreateRecurringTransactionEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost("/", async (
            CreateRecurringTransactionCommand command,
            IHandler<CreateRecurringTransactionCommand, Result<CreateRecurringTransactionResult>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(command, cancellationToken);

            if (result.IsFailure)
            {
                return result.ToProblemResult(httpContext);
            }

            var rule = result.Value.RecurringTransaction;
            return Results.Created($"/api/recurring-transactions/{rule.Id}", rule);
        })
        .Produces<RecurringTransactionDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization()
        .WithName("CreateRecurringTransaction")
        .WithSummary("Create recurring transaction")
        .WithDescription("Creates a recurring transaction rule. Dates that are already due are processed immediately.");
    }
}
