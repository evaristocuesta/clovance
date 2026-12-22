using Clovance.ApiService.Features.Version;
using Clovance.ApiService.Features.Version.GetVersion;

namespace Clovance.UnitTests.Features.Version;

public class ApiVersionTests
{
    [Fact]
    public void Format_ReturnsInformationalVersionWithoutBuildMetadata()
    {
        var result = ApiVersion.Format("1.2.0-beta1+abcdef123456", new System.Version(9, 9, 9));

        Assert.Equal("1.2.0-beta1", result);
    }

    [Fact]
    public void Format_UsesInformationalVersionWhenPresent()
    {
        var result = ApiVersion.Format(" v1.2.0 ", null);

        Assert.Equal("v1.2.0", result);
    }

    [Fact]
    public void Format_FallsBackToAssemblyVersion()
    {
        Assert.Equal("1.2.3", ApiVersion.Format(null, new System.Version(1, 2, 3, 4)));
        Assert.Equal("1.2.0", ApiVersion.Format("", new System.Version(1, 2)));
    }

    [Fact]
    public void Format_DefaultsToZeroVersionWhenNothingIsAvailable()
    {
        Assert.Equal("0.0.0", ApiVersion.Format(null, null));
        Assert.Equal("0.0.0", ApiVersion.Format("   ", null));
    }

    [Fact]
    public void GetVersion_ReadsCurrentAssemblyWithoutMetadata()
    {
        var version = ApiVersion.GetVersion(typeof(ApiVersion).Assembly);

        Assert.False(string.IsNullOrWhiteSpace(version));
        Assert.DoesNotContain('+', version);
    }

    [Fact]
    public async Task GetVersionQueryHandler_ReturnsCurrentApiVersion()
    {
        var handler = new GetVersionQueryHandler();

        var result = await handler.HandleAsync(
            new GetVersionQuery(),
            TestContext.Current.CancellationToken);

        Assert.Equal(ApiVersion.GetVersion(typeof(Program).Assembly), result.Version);
    }
}
