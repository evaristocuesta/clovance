using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.Categories.GetCategoryById;

public class GetCategoryByIdEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/{id:guid}", async (
            Guid id,
            IHandler<GetCategoryByIdQuery, Result<GetCategoryByIdResult>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetCategoryByIdQuery(Id: id), cancellationToken);

            if (result.IsFailure)
            {
                return result.ToProblemResult(httpContext);
            }

            return Results.Ok(result.Value.Category);
        })
        .Produces<CategoryDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization()
        .WithName("GetCategoryById")
        .WithSummary("Get category by ID")
        .WithDescription("Retrieves a category by its unique identifier.");
    }
}
