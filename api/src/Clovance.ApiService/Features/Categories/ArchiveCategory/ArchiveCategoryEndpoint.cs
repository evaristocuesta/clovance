using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.Categories.ArchiveCategory;

public class ArchiveCategoryEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapDelete("/{id:guid}", async (
            Guid id,
            Guid? reassignTo,
            IHandler<ArchiveCategoryCommand, Result> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new ArchiveCategoryCommand(Id: id, ReassignTo: reassignTo),
                cancellationToken);

            return result.IsSuccess ? Results.NoContent() : result.ToProblemResult(httpContext);
        })
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .RequireAuthorization(policy => policy.RequireRole("Admin"))
        .WithName("ArchiveCategory")
        .WithSummary("Archive Category")
        .WithDescription(
            "Archives a category. A category in use must be archived with a reassignment target.");
    }
}
