using Clovance.ApiService.Features.Shared;

namespace Clovance.ApiService.Features.Version.GetVersion;

public class GetVersionQueryHandler : IHandler<GetVersionQuery, GetVersionResult>
{
    public Task<GetVersionResult> HandleAsync(GetVersionQuery query, CancellationToken cancellationToken)
    {
        var version = ApiVersion.GetVersion(typeof(Program).Assembly);
        return Task.FromResult(new GetVersionResult(version));
    }
}
