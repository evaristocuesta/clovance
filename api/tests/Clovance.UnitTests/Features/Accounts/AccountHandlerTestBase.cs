using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Infrastructure.Database;
using Clovance.ApiService.Infrastructure.ExternalServices;
using Microsoft.AspNetCore.Http;
using NSubstitute;

namespace Clovance.UnitTests.Features.Accounts;

public abstract class AccountHandlerTestBase : FeatureTestBase
{
    protected ClovanceDbContext Context { get; }
    protected IHttpContextAccessor HttpContextAccessor { get; }
    protected ICurrencyConverter CurrencyConverter { get; }

    protected AccountHandlerTestBase()
    {
        Context = TestDbContextFactory.CreateInMemoryDbContext();
        HttpContextAccessor = Substitute.For<IHttpContextAccessor>();
        CurrencyConverter = Substitute.For<ICurrencyConverter>();
        CurrencyConverter
            .GetExchangeRatesAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase));
    }

    protected void Authenticate(Guid userId)
    {
        FeatureTestBase.Authenticate(HttpContextAccessor, userId);
    }

    protected static Account CreateAccount(string name, AccountType type, string currency, Guid? createdBy = null)
    {
        return Account.Create(name, type, currency, createdBy ?? Guid.CreateVersion7());
    }
}
