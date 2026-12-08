using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Clovance.ApiService.Infrastructure.Database;

/// <summary>
/// Lets the EF Core tools build the model without the Aspire host. The connection string is
/// only used to pick the provider; no connection is opened while scaffolding a migration.
/// </summary>
public sealed class ClovanceDbContextFactory : IDesignTimeDbContextFactory<ClovanceDbContext>
{
    public ClovanceDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ClovanceDbContext>()
            .UseNpgsql("Host=localhost;Database=clovance-design;Username=postgres;Password=postgres")
            .UseSnakeCaseNamingConvention()
            .Options;

        return new ClovanceDbContext(options);
    }
}
