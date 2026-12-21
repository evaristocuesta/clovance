using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.Transactions.DescriptionSuggestions;

public class DescriptionSuggestionsEndpoint : IApiEndPoint
{
    public void MapApiEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/description-suggestions", async (
            string? query,
            TransactionType? type,
            bool? includeAllTypes,
            int? limit,
            IHandler<DescriptionSuggestionsQuery, Result<IReadOnlyList<DescriptionSuggestionDto>>> handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            // A missing query string must reach the validator instead of being rejected by the
            // framework as an unhandled BadHttpRequestException (which surfaced as a 500).
            var request = new DescriptionSuggestionsQuery(
                query ?? string.Empty,
                type,
                limit ?? 8,
                includeAllTypes ?? false);
            var result = await handler.HandleAsync(request, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.ToProblemResult(httpContext);
        })
        .Produces<IReadOnlyList<DescriptionSuggestionDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization()
        .WithName("GetDescriptionSuggestions")
        .WithSummary("Get description suggestions")
        .WithDescription("Returns previously used descriptions that contain the given text, most recently used first.");
    }
}
