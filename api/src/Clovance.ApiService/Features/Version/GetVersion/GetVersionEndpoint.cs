using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.Version.GetVersion;

public class GetVersionEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/", async (
            IHandler<GetVersionQuery, GetVersionResult> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetVersionQuery(), cancellationToken);
            return Results.Ok(result);
        })
        .Produces<GetVersionResult>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization()
        .WithName("GetVersion")
        .WithSummary("Get API version")
        .WithDescription("Returns the installed API version.");
    }
}
