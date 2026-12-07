namespace Clovance.ApiService.Infrastructure.Database;

internal static class LikePattern
{
    /// <summary>
    /// Escapes LIKE/ILIKE metacharacters so user-provided text is matched literally.
    /// The escape character must match the one declared after <c>ESCAPE</c> in the query.
    /// </summary>
    public static string Escape(string value) => value
        .Replace("!", "!!", StringComparison.Ordinal)
        .Replace("%", "!%", StringComparison.Ordinal)
        .Replace("_", "!_", StringComparison.Ordinal);
}
