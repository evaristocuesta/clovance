using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Accounts.GetAccountTotals;
using NSubstitute;

namespace Clovance.UnitTests.Features.Accounts;

public class GetAccountTotalsQueryHandlerTests : AccountHandlerTestBase
{
    private readonly GetAccountTotalsQueryHandler _handler;

    public GetAccountTotalsQueryHandlerTests()
    {
        _handler = new GetAccountTotalsQueryHandler(Context, CurrencyConverter);
    }

    [Fact]
    public async Task HandleAsync_WhenActiveAccountsHaveBalances_ReturnsAssetsLiabilitiesAndNetWorth()
    {
        var userId = Guid.CreateVersion7();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var checking = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var mortgage = CreateAccount("Mortgage", AccountType.Mortgage, "EUR", userId);

        await Context.Accounts.AddRangeAsync(checking, mortgage);
        await Context.Transactions.AddRangeAsync(
            Transaction.CreateOpeningBalance(1000m, "Opening", checking.Id.Value, today, userId),
            Transaction.CreateOpeningBalance(-400m, "Opening", mortgage.Id.Value, today, userId));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new GetAccountTotalsQuery("eur"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("EUR", result.Value.Currency);
        Assert.Equal(1000m, result.Value.Assets);
        Assert.Equal(-400m, result.Value.Liabilities);
        Assert.Equal(600m, result.Value.NetWorth);
        await CurrencyConverter.DidNotReceiveWithAnyArgs()
            .GetExchangeRatesAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandleAsync_WhenAccountsUseDifferentCurrencies_ConvertsTotalsToRequestedCurrency()
    {
        var userId = Guid.CreateVersion7();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var checking = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var savings = CreateAccount("Savings", AccountType.Savings, "USD", userId);
        var loan = CreateAccount("Loan", AccountType.Loan, "USD", userId);

        await Context.Accounts.AddRangeAsync(checking, savings, loan);
        await Context.Transactions.AddRangeAsync(
            Transaction.CreateOpeningBalance(100m, "Opening", checking.Id.Value, today, userId),
            Transaction.CreateOpeningBalance(110m, "Opening", savings.Id.Value, today, userId),
            Transaction.CreateOpeningBalance(-55m, "Opening", loan.Id.Value, today, userId));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        CurrencyConverter
            .GetExchangeRatesAsync("EUR", Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase) { ["USD"] = 1.1m });

        var result = await _handler.HandleAsync(
            new GetAccountTotalsQuery("EUR"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(200m, result.Value.Assets);
        Assert.Equal(-50m, result.Value.Liabilities);
        Assert.Equal(150m, result.Value.NetWorth);
    }

    [Fact]
    public async Task HandleAsync_WhenOpeningBalanceIsDatedInTheFuture_ExcludesItFromTotals()
    {
        var userId = Guid.CreateVersion7();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var futureDate = today.AddMonths(2);
        var checking = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var loan = CreateAccount("Loan", AccountType.Loan, "EUR", userId);
        var futureChecking = CreateAccount("Future Checking", AccountType.Checking, "EUR", userId);

        await Context.Accounts.AddRangeAsync(checking, loan, futureChecking);
        await Context.Transactions.AddRangeAsync(
            Transaction.CreateOpeningBalance(800m, "Opening", checking.Id.Value, today, userId),
            Transaction.CreateOpeningBalance(-1000m, "Opening", loan.Id.Value, today, userId),
            Transaction.CreateOpeningBalance(5000m, "Opening", futureChecking.Id.Value, futureDate, userId));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new GetAccountTotalsQuery("EUR"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(800m, result.Value.Assets);
        Assert.Equal(-1000m, result.Value.Liabilities);
        Assert.Equal(-200m, result.Value.NetWorth);
    }

    [Fact]
    public async Task HandleAsync_WhenAccountIsArchived_ExcludesItFromTotals()
    {
        var userId = Guid.CreateVersion7();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var checking = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var archived = CreateAccount("Old Checking", AccountType.Checking, "EUR", userId);
        archived.SoftDelete(userId);

        await Context.Accounts.AddRangeAsync(checking, archived);
        await Context.Transactions.AddRangeAsync(
            Transaction.CreateOpeningBalance(300m, "Opening", checking.Id.Value, today, userId),
            Transaction.CreateOpeningBalance(900m, "Opening", archived.Id.Value, today, userId));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new GetAccountTotalsQuery("EUR"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(300m, result.Value.Assets);
        Assert.Equal(0m, result.Value.Liabilities);
        Assert.Equal(300m, result.Value.NetWorth);
    }

    [Fact]
    public async Task HandleAsync_WhenNoActiveAccountsExist_ReturnsZeroTotals()
    {
        var userId = Guid.CreateVersion7();
        var archived = CreateAccount("Old Checking", AccountType.Checking, "EUR", userId);
        archived.SoftDelete(userId);

        await Context.Accounts.AddAsync(archived, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new GetAccountTotalsQuery("usd"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("USD", result.Value.Currency);
        Assert.Equal(0m, result.Value.Assets);
        Assert.Equal(0m, result.Value.Liabilities);
        Assert.Equal(0m, result.Value.NetWorth);
    }
}
