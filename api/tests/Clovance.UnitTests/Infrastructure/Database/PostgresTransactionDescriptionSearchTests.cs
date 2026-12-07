using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.UnitTests.Infrastructure.Database;

public class PostgresTransactionDescriptionSearchTests
{
    private static string GetSql(string searchText)
    {
        var options = new DbContextOptionsBuilder<ClovanceDbContext>()
            .UseNpgsql("Host=localhost;Database=test;Username=test;Password=test")
            .UseSnakeCaseNamingConvention()
            .Options;

        using var dbContext = new ClovanceDbContext(options);
        var search = new PostgresTransactionDescriptionSearch(dbContext);

        return search.FindMatchingTransactionIds(searchText).ToQueryString();
    }

    [Fact]
    public void FindMatchingTransactionIds_SendsTheSearchTextAsAParameter()
    {
        const string payload = "x'; DROP TABLE transactions; --";

        var sql = GetSql(payload);

        // FromSqlInterpolated turns the interpolation holes into DbParameters. If this
        // query were rewritten with FromSqlRaw and a concatenated string, the payload
        // would appear in the SQL text instead of "@p0".
        Assert.Contains(
            "WHERE lower(public.f_unaccent(description)) ILIKE lower(public.f_unaccent(@p0)) ESCAPE '!'",
            sql);
    }

    [Fact]
    public void FindMatchingTransactionIds_EscapesLikeWildcardsInTheParameter()
    {
        var sql = GetSql("100%_!");

        Assert.Contains("%100!%!_!!%", sql);
    }
}
