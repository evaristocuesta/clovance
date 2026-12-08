using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.Categories.RestoreCategory;

public class RestoreCategoryEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost("/{id:guid}/restore", async (
            Guid id,
            IHandler<RestoreCategoryCommand, Result> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new RestoreCategoryCommand(Id: id), cancellationToken);

            return result.IsSuccess ? Results.NoContent() : result.ToProblemResult(httpContext);
        })
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .RequireAuthorization(policy => policy.RequireRole("Admin"))
        .WithName("RestoreCategory")
        .WithSummary("Restore Category")
        .WithDescription("Restores a previously archived category.");
    }
}
