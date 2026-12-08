using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.Categories.CreateCategory;

public class CreateCategoryEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost("/", async (
            CreateCategoryCommand command,
            IHandler<CreateCategoryCommand, Result<CreateCategoryResult>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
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
        .ProducesProblem(StatusCodes.Status409Conflict)
        .RequireAuthorization(policy => policy.RequireRole("Admin"))
        .WithName("CreateCategory")
        .WithSummary("Create Category")
        .WithDescription("Creates a category, optionally nested under a parent category.");
    }
}
