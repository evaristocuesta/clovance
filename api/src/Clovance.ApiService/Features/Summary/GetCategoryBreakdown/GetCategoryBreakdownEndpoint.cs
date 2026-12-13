using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.Summary.GetCategoryBreakdown;

public class GetCategoryBreakdownEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/category-breakdown", async (
            string currency,
            int? month,
            int? year,
            string? type,
            Guid? accountId,
            IHandler<GetCategoryBreakdownQuery, Result<GetCategoryBreakdownResult>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var query = new GetCategoryBreakdownQuery(
                Month: month,
                Year: year,
                Currency: currency,
                Type: type,
                AccountId: accountId);

            var result = await handler.HandleAsync(query, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.ToProblemResult(httpContext);
        })
        .Produces<GetCategoryBreakdownResult>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization()
        .WithName("GetCategoryBreakdown")
        .WithSummary("Get the category breakdown of a month")
        .WithDescription("Returns how much of the month's income or expenses belongs to each root category, with child categories rolled up into their parent, converted to the requested currency.");
    }
}
