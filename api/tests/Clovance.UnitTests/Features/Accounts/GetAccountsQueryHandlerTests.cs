using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Accounts.GetAccounts;

namespace Clovance.UnitTests.Features.Accounts;

public class GetAccountsQueryHandlerTests : AccountHandlerTestBase
{
    private readonly GetAccountsQueryHandler _handler;

    public GetAccountsQueryHandlerTests()
    {
        _handler = new GetAccountsQueryHandler(Context);
    }

    [Fact]
    public async Task HandleAsync_WhenAccountsExist_ReturnsAllAccounts()
    {
        var userId = Guid.CreateVersion7();
        var account1 = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var account2 = CreateAccount("Savings", AccountType.Savings, "USD", userId);

        await Context.Accounts.AddRangeAsync(account1, account2);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(new GetAccountsQuery(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Accounts.Count());
        Assert.Contains(result.Value.Accounts, a => a.Name == "Checking" && a.Currency == "EUR");
        Assert.Contains(result.Value.Accounts, a => a.Name == "Savings" && a.Currency == "USD");
    }

    [Fact]
    public async Task HandleAsync_WhenAccountsHaveTransactions_ReturnsBalanceUpToToday()
    {
        var userId = Guid.CreateVersion7();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var futureDate = today.AddDays(1);
        var checking = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var savings = CreateAccount("Savings", AccountType.Savings, "USD", userId);

        await Context.Accounts.AddRangeAsync(checking, savings);

        var opening = Transaction.CreateOpeningBalance(1000m, "Opening", checking.Id.Value, today, userId);
        var income = Transaction.Create(500m, TransactionType.Income, "Salary", checking.Id.Value, today, userId);
        var expense = Transaction.Create(-120.50m, TransactionType.Expense, "Groceries", checking.Id.Value, today, userId);
        var futureExpense = Transaction.Create(-999m, TransactionType.Expense, "Future", checking.Id.Value, futureDate, userId);
        var usdOpening = Transaction.CreateOpeningBalance(250m, "Opening", savings.Id.Value, today, userId);

        await Context.Transactions.AddRangeAsync(opening, income, expense, futureExpense, usdOpening);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(new GetAccountsQuery(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1379.50m, result.Value.Accounts.Single(a => a.Id == checking.Id.Value).Balance);
        Assert.Equal(250m, result.Value.Accounts.Single(a => a.Id == savings.Id.Value).Balance);
        Assert.Equal("USD", result.Value.Accounts.Single(a => a.Id == savings.Id.Value).Currency);
    }

    [Fact]
    public async Task HandleAsync_WhenOpeningBalanceIsDatedInTheFuture_ExcludesItFromBalance()
    {
        var userId = Guid.CreateVersion7();
        var futureDate = DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(2);
        var account = CreateAccount("Future checking", AccountType.Checking, "EUR", userId);

        await Context.Accounts.AddAsync(account, TestContext.Current.CancellationToken);
        await Context.Transactions.AddAsync(
            Transaction.CreateOpeningBalance(900m, "Opening", account.Id.Value, futureDate, userId),
            TestContext.Current.CancellationToken);
        await Context.Transactions.AddAsync(
            Transaction.Create(-50m, TransactionType.Expense, "Future expense", account.Id.Value, futureDate, userId),
            TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(new GetAccountsQuery(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(0m, Assert.Single(result.Value.Accounts).Balance);
    }

    [Fact]
    public async Task HandleAsync_WhenAccountIsArchived_ReturnsZeroBalance()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Old checking", AccountType.Checking, "EUR", userId);
        account.SoftDelete(userId);

        await Context.Accounts.AddAsync(account, TestContext.Current.CancellationToken);
        await Context.Transactions.AddAsync(
            Transaction.CreateOpeningBalance(500m, "Opening", account.Id.Value, DateOnly.FromDateTime(DateTime.UtcNow), userId),
            TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(new GetAccountsQuery(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var accountDto = Assert.Single(result.Value.Accounts);
        Assert.True(accountDto.IsDeleted);
        Assert.Equal(0m, accountDto.Balance);
    }
}
