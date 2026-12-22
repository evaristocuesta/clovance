using System.Reflection;

namespace Clovance.ApiService.Features.Version;

public static class ApiVersion
{
    public static string GetVersion(Assembly assembly)
    {
        var informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;
        var assemblyVersion = assembly.GetName().Version;

        return Format(informationalVersion, assemblyVersion);
    }

    public static string Format(string? informationalVersion, System.Version? assemblyVersion)
    {
        if (!string.IsNullOrWhiteSpace(informationalVersion))
        {
            var metadataIndex = informationalVersion.IndexOf('+');
            var version = metadataIndex >= 0
                ? informationalVersion[..metadataIndex]
                : informationalVersion;

            if (!string.IsNullOrWhiteSpace(version))
            {
                return version.Trim();
            }
        }

        if (assemblyVersion is not null)
        {
            return $"{assemblyVersion.Major}.{assemblyVersion.Minor}.{Math.Max(assemblyVersion.Build, 0)}";
        }

        return "0.0.0";
    }
}
