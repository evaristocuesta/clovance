using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.Categories.ReorderCategories;

public class ReorderCategoriesEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPut("/reorder", async (
            ReorderCategoriesCommand command,
            IHandler<ReorderCategoriesCommand, Result> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(command, cancellationToken);

            return result.IsSuccess ? Results.NoContent() : result.ToProblemResult(httpContext);
        })
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization(policy => policy.RequireRole("Admin"))
        .WithName("ReorderCategories")
        .WithSummary("Reorder Categories")
        .WithDescription("Stores the display order of the given categories.");
    }
}
