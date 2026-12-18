using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.Accounts.GetAccountTotals;

public class GetAccountTotalsEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/totals", async (
            string currency,
            IHandler<GetAccountTotalsQuery, Result<GetAccountTotalsResult>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetAccountTotalsQuery(currency), cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.ToProblemResult(httpContext);
        })
        .Produces<GetAccountTotalsResult>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization()
        .WithName("GetAccountTotals")
        .WithSummary("Get Account Totals")
        .WithDescription("Returns the net worth, assets and liabilities of active accounts converted to the requested currency.");
    }
}
