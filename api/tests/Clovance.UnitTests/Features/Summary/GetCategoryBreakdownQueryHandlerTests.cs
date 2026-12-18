using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Summary.GetCategoryBreakdown;
using NSubstitute;

namespace Clovance.UnitTests.Features.Summary;

public class GetCategoryBreakdownQueryHandlerTests : SummaryHandlerTestBase
{
    private readonly GetCategoryBreakdownQueryHandler _handler;

    public GetCategoryBreakdownQueryHandlerTests()
    {
        _handler = new GetCategoryBreakdownQueryHandler(Context, CurrencyConverter);
    }

    [Fact]
    public async Task HandleAsync_RollsChildAmountsUpIntoTheParentCategory()
    {
        var userId = Guid.CreateVersion7();
        var checking = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var everyday = CreateCategory("Everyday", CategoryType.Expense, null, "#22C55E", userId);
        var groceries = CreateCategory("Groceries", CategoryType.Expense, everyday, null, userId);
        var dining = CreateCategory("Dining out", CategoryType.Expense, everyday, null, userId);
        var home = CreateCategory("Home", CategoryType.Expense, null, "#3B82F6", userId);

        await Context.Accounts.AddAsync(checking, TestContext.Current.CancellationToken);
        await Context.Categories.AddRangeAsync(
            new[] { everyday, groceries, dining, home },
            TestContext.Current.CancellationToken);

        await Context.Transactions.AddRangeAsync(
            new[]
            {
                CreateExpense(40m, "Groceries", checking, groceries, new DateOnly(2025, 5, 4), userId),
                CreateExpense(25m, "Dining", checking, dining, new DateOnly(2025, 5, 12), userId),
                CreateExpense(35m, "Rent", checking, home, new DateOnly(2025, 5, 1), userId),
            },
            TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new GetCategoryBreakdownQuery(Month: 5, Year: 2025, Currency: "EUR", Type: "Expense"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);

        var slices = result.Value.Slices;
        Assert.Equal(100m, result.Value.Total);
        Assert.Equal(2, slices.Count);

        var everydaySlice = Assert.Single(slices, slice => slice.CategoryId == everyday.Id.Value);
        Assert.Equal(65m, everydaySlice.Amount);
        Assert.Equal(65m, everydaySlice.Percentage);
        Assert.Equal("Everyday", everydaySlice.Name);
        Assert.Equal("#22C55E", everydaySlice.Color);

        Assert.Equal(35m, slices[1].Amount);
    }

    [Fact]
    public async Task HandleAsync_GroupsUncategorizedTransactionsIntoASingleSlice()
    {
        var userId = Guid.CreateVersion7();
        var checking = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var groceries = CreateCategory("Groceries", CategoryType.Expense, null, null, userId);

        await Context.Accounts.AddAsync(checking, TestContext.Current.CancellationToken);
        await Context.Categories.AddAsync(groceries, TestContext.Current.CancellationToken);

        await Context.Transactions.AddRangeAsync(
            new[]
            {
                CreateExpense(75m, "No category", checking, null, new DateOnly(2025, 6, 2), userId),
                CreateExpense(25m, "Also none", checking, null, new DateOnly(2025, 6, 9), userId),
                CreateExpense(100m, "Groceries", checking, groceries, new DateOnly(2025, 6, 10), userId),
            },
            TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new GetCategoryBreakdownQuery(Month: 6, Year: 2025, Currency: "EUR", Type: "Expense"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);

        var uncategorized = Assert.Single(result.Value.Slices, slice => slice.CategoryId is null);
        Assert.Equal(100m, uncategorized.Amount);
        Assert.Equal(50m, uncategorized.Percentage);
        Assert.Null(uncategorized.Name);
        Assert.Null(uncategorized.Color);
        Assert.Equal(200m, result.Value.Total);
    }

    [Fact]
    public async Task HandleAsync_FiltersByTypeAndMonth()
    {
        var userId = Guid.CreateVersion7();
        var checking = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var salary = CreateCategory("Salary", CategoryType.Income, null, "#22C55E", userId);
        var groceries = CreateCategory("Groceries", CategoryType.Expense, null, null, userId);

        await Context.Accounts.AddAsync(checking, TestContext.Current.CancellationToken);
        await Context.Categories.AddRangeAsync(
            new[] { salary, groceries },
            TestContext.Current.CancellationToken);

        var salaryTransaction = Transaction.Create(
            2000m, TransactionType.Income, "Salary", checking.Id.Value, new DateOnly(2025, 7, 1), userId);
        salaryTransaction.ChangeCategory(salary.Id, userId);

        await Context.Transactions.AddRangeAsync(
            new[]
            {
                salaryTransaction,
                CreateExpense(50m, "Groceries", checking, groceries, new DateOnly(2025, 7, 5), userId),
                Transaction.Create(500m, TransactionType.Income, "Bonus", checking.Id.Value, new DateOnly(2025, 8, 1), userId),
            },
            TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var income = await _handler.HandleAsync(
            new GetCategoryBreakdownQuery(Month: 7, Year: 2025, Currency: "EUR", Type: "Income"),
            TestContext.Current.CancellationToken);

        Assert.True(income.IsSuccess);
        Assert.Equal(CategoryType.Income, income.Value.Type);
        Assert.Equal(2000m, income.Value.Total);
        Assert.Equal(salary.Id.Value, Assert.Single(income.Value.Slices).CategoryId);

        var expense = await _handler.HandleAsync(
            new GetCategoryBreakdownQuery(Month: 7, Year: 2025, Currency: "EUR", Type: "Expense"),
            TestContext.Current.CancellationToken);

        Assert.True(expense.IsSuccess);
        Assert.Equal(50m, expense.Value.Total);
    }

    [Fact]
    public async Task HandleAsync_CountsOnlyTheNegativeLegOfACategorizedLoanPaymentAsExpense()
    {
        var userId = Guid.CreateVersion7();
        var checking = CreateAccount("Caja Rural", AccountType.Checking, "EUR", userId);
        var mortgage = CreateAccount("Hipoteca", AccountType.Mortgage, "EUR", userId);
        var home = CreateCategory("Rent/Mortgage", CategoryType.Expense, null, "#3B82F6", userId);

        await Context.Accounts.AddRangeAsync(
            new[] { checking, mortgage },
            TestContext.Current.CancellationToken);
        await Context.Categories.AddAsync(home, TestContext.Current.CancellationToken);

        var payment = Transaction.CreateLoanPayment(
            500m,
            200m,
            "Mortgage payment",
            checking.Id.Value,
            mortgage.Id.Value,
            new DateOnly(2025, 10, 1),
            userId);
        payment.From.ChangeCategory(home.Id, userId);
        payment.To.ChangeCategory(home.Id, userId);

        await Context.Transactions.AddRangeAsync(
            new[] { payment.From, payment.To },
            TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var expense = await _handler.HandleAsync(
            new GetCategoryBreakdownQuery(Month: 10, Year: 2025, Currency: "EUR", Type: "Expense"),
            TestContext.Current.CancellationToken);

        Assert.True(expense.IsSuccess);
        Assert.Equal(500m, expense.Value.Total);
        var slice = Assert.Single(expense.Value.Slices);
        Assert.Equal(home.Id.Value, slice.CategoryId);
        Assert.Equal("Rent/Mortgage", slice.Name);
        Assert.Equal("#3B82F6", slice.Color);
        Assert.Equal(500m, slice.Amount);

        var income = await _handler.HandleAsync(
            new GetCategoryBreakdownQuery(Month: 10, Year: 2025, Currency: "EUR", Type: "Income"),
            TestContext.Current.CancellationToken);

        Assert.True(income.IsSuccess);
        Assert.Equal(0m, income.Value.Total);
        Assert.Empty(income.Value.Slices);
    }

    [Fact]
    public async Task HandleAsync_ConvertsAmountsToTheRequestedCurrency()
    {
        var userId = Guid.CreateVersion7();
        var dollars = CreateAccount("Dollars", AccountType.Checking, "USD", userId);
        var groceries = CreateCategory("Groceries", CategoryType.Expense, null, null, userId);

        CurrencyConverter
            .GetExchangeRatesAsync("EUR", Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
            {
                ["USD"] = 1.25m
            });

        await Context.Accounts.AddAsync(dollars, TestContext.Current.CancellationToken);
        await Context.Categories.AddAsync(groceries, TestContext.Current.CancellationToken);

        await Context.Transactions.AddAsync(
            CreateExpense(100m, "Groceries", dollars, groceries, new DateOnly(2025, 9, 3), userId),
            TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new GetCategoryBreakdownQuery(Month: 9, Year: 2025, Currency: "EUR", Type: "Expense"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(80m, result.Value.Total);
    }

    [Fact]
    public async Task HandleAsync_WithoutTransactions_ReturnsAnEmptyBreakdown()
    {
        var result = await _handler.HandleAsync(
            new GetCategoryBreakdownQuery(Month: 1, Year: 2025, Currency: "EUR", Type: "Expense"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(0m, result.Value.Total);
        Assert.Empty(result.Value.Slices);
    }

    private static Category CreateCategory(
        string name,
        CategoryType type,
        Category? parent,
        string? color,
        Guid userId)
    {
        return Category.Create(
            CategoryName.Create(name),
            type,
            parent,
            color is null ? null : CategoryColor.Create(color),
            sortOrder: 0,
            createdBy: userId);
    }

    private static Transaction CreateExpense(
        decimal amount,
        string description,
        Account account,
        Category? category,
        DateOnly date,
        Guid userId)
    {
        var transaction = Transaction.Create(
            -amount,
            TransactionType.Expense,
            description,
            account.Id.Value,
            date,
            userId);

        if (category is not null)
        {
            transaction.ChangeCategory(category.Id, userId);
        }

        return transaction;
    }
}
