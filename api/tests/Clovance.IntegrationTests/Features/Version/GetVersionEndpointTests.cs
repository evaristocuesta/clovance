using System.Net;
using System.Net.Http.Json;
using Clovance.ApiService.Features.Version;
using Clovance.ApiService.Features.Version.GetVersion;

namespace Clovance.IntegrationTests.Features.Version;

public class GetVersionEndpointTests : IntegrationTestBase
{
    public GetVersionEndpointTests(AspireFixture fixture) : base(fixture)
    {
    }

    [Fact]
    public async Task GetVersionEndpoint_ReturnsVersion_ForAuthenticatedUser()
    {
        AuthenticateAsRegularUser();

        var response = await Client.GetAsync("/api/version", TestContext.Current.CancellationToken);
        var result = await response.Content.ReadFromJsonAsync<GetVersionResult>(
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result!.Version));
        Assert.DoesNotContain('+', result.Version);
        Assert.Equal(ApiVersion.GetVersion(typeof(Program).Assembly), result.Version);
    }

    [Fact]
    public async Task GetVersionEndpoint_ReturnsUnauthorized_ForUnauthenticatedUser()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/version", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
