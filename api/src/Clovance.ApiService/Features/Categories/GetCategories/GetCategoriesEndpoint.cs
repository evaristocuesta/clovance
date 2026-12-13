using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.Categories.GetCategories;

public class GetCategoriesEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/", async (
            CategoryType? type,
            bool? includeArchived,
            IHandler<GetCategoriesQuery, Result<GetCategoriesResult>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new GetCategoriesQuery(type, includeArchived ?? false),
                cancellationToken);

            if (result.IsFailure)
            {
                return result.ToProblemResult(httpContext);
            }

            return Results.Ok(result.Value.Categories);
        })
        .Produces<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization()
        .WithName("GetCategories")
        .WithSummary("Get Categories")
        .WithDescription("Retrieves the category tree, optionally filtered by type.");
    }
}
