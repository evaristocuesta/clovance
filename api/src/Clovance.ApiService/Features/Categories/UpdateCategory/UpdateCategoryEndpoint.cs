using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.Categories.UpdateCategory;

public class UpdateCategoryEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPut("/{id:guid}", async (
            UpdateCategoryRequest request,
            IHandler<UpdateCategoryCommand, Result<UpdateCategoryResult>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken,
            Guid id) =>
        {
            var command = new UpdateCategoryCommand(
                Id: id,
                Name: request.Name,
                ParentId: request.ParentId,
                Color: request.Color,
                Version: request.Version);

            var result = await handler.HandleAsync(command, cancellationToken);

            if (result.IsFailure)
            {
                return result.ToProblemResult(httpContext);
            }

            return Results.Ok(result.Value.Category);
        })
        .Produces<CategoryDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .RequireAuthorization(policy => policy.RequireRole("Admin"))
        .WithName("UpdateCategory")
        .WithSummary("Update Category")
        .WithDescription("Updates the name, parent, icon, or color of an existing category.");
    }
}
