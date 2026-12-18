using System.Net;
using System.Net.Http.Json;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Categories;
using Clovance.ApiService.Features.Categories.CreateCategory;
using Clovance.ApiService.Features.Summary.GetCategoryBreakdown;
using Clovance.ApiService.Features.Transactions;
using Clovance.ApiService.Features.Transactions.CreateLoanPayment;
using Clovance.ApiService.Features.Transactions.CreateTransaction;

namespace Clovance.IntegrationTests.Features.Summary;

public class GetCategoryBreakdownEndpointTests : SummaryIntegrationTestBase
{
    public GetCategoryBreakdownEndpointTests(AspireFixture fixture) : base(fixture)
    {
    }

    [Fact]
    public async Task GetCategoryBreakdown_ReturnsRootSlicesIncludingUncategorized()
    {
        AuthenticateAsAdminUser();

        var account = await CreateAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");

        var everyday = await CreateCategoryAsync($"Everyday-{marker}", CategoryType.Expense, null, "#22C55E");
        var groceries = await CreateCategoryAsync($"Groceries-{marker}", CategoryType.Expense, everyday.Id, null);
        var home = await CreateCategoryAsync($"Home-{marker}", CategoryType.Expense, null, "#3B82F6");

        await CreateExpenseAsync(account.Id, -40m, $"Groceries-{marker}", new DateOnly(2025, 5, 4), groceries.Id);
        await CreateExpenseAsync(account.Id, -60m, $"Groceries-{marker}", new DateOnly(2025, 5, 20), groceries.Id);
        await CreateExpenseAsync(account.Id, -25m, $"Rent-{marker}", new DateOnly(2025, 5, 1), home.Id);
        await CreateExpenseAsync(account.Id, -15m, $"Unknown-{marker}", new DateOnly(2025, 5, 9), null);

        var result = await GetBreakdownAsync(month: 5, year: 2025, type: "Expense");

        Assert.Equal(140m, result.Total);
        Assert.Equal(3, result.Slices.Count);

        var grocerySlice = Assert.Single(result.Slices, slice => slice.CategoryId == everyday.Id);
        Assert.Equal(100m, grocerySlice.Amount);
        Assert.Equal("#22C55E", grocerySlice.Color);
        Assert.Equal($"Everyday-{marker}", grocerySlice.Name);

        var homeSlice = Assert.Single(result.Slices, slice => slice.CategoryId == home.Id);
        Assert.Equal(25m, homeSlice.Amount);

        var uncategorized = Assert.Single(result.Slices, slice => slice.CategoryId is null);
        Assert.Equal(15m, uncategorized.Amount);
        Assert.Null(uncategorized.Name);
    }

    [Fact]
    public async Task GetCategoryBreakdown_SeparatesIncomeFromExpenses()
    {
        AuthenticateAsAdminUser();

        var account = await CreateAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");

        var salary = await CreateCategoryAsync($"Salary-{marker}", CategoryType.Income, null, "#22C55E");
        var groceries = await CreateCategoryAsync($"Groceries-{marker}", CategoryType.Expense, null, null);

        await CreateIncomeAsync(account.Id, 2000m, $"Salary-{marker}", new DateOnly(2025, 6, 1), salary.Id);
        await CreateExpenseAsync(account.Id, -50m, $"Groceries-{marker}", new DateOnly(2025, 6, 2), groceries.Id);

        var income = await GetBreakdownAsync(month: 6, year: 2025, type: "Income");
        var expense = await GetBreakdownAsync(month: 6, year: 2025, type: "Expense");

        Assert.Equal(CategoryType.Income, income.Type);
        Assert.Equal(2000m, income.Total);
        Assert.Equal(salary.Id, Assert.Single(income.Slices).CategoryId);

        Assert.Equal(CategoryType.Expense, expense.Type);
        Assert.Equal(50m, expense.Total);
    }

    [Fact]
    public async Task GetCategoryBreakdown_CountsOnlyTheNegativeLegOfACategorizedLoanPayment()
    {
        AuthenticateAsAdminUser();

        var fromAccount = await CreateAssetAccountAsync();
        var toAccount = await CreateLiabilityAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var home = await CreateCategoryAsync($"Rent-Mortgage-{marker}", CategoryType.Expense, null, "#3B82F6");

        var paymentResponse = await Client.PostAsJsonAsync(
            "/api/transactions/loan-payment",
            new CreateLoanPaymentCommand(
                new DateOnly(2025, 10, 1),
                $"Mortgage-{marker}",
                500m,
                200m,
                fromAccount.Id,
                toAccount.Id,
                home.Id),
            TestContext.Current.CancellationToken);
        paymentResponse.EnsureSuccessStatusCode();

        var expense = await GetBreakdownAsync(month: 10, year: 2025, type: "Expense");

        Assert.Equal(500m, expense.Total);
        var slice = Assert.Single(expense.Slices);
        Assert.Equal(home.Id, slice.CategoryId);
        Assert.Equal($"Rent-Mortgage-{marker}", slice.Name);
        Assert.Equal(500m, slice.Amount);

        var income = await GetBreakdownAsync(month: 10, year: 2025, type: "Income");

        Assert.Equal(0m, income.Total);
        Assert.Empty(income.Slices);
    }

    [Fact]
    public async Task GetCategoryBreakdown_FiltersByAccount()
    {
        AuthenticateAsAdminUser();

        var first = await CreateAssetAccountAsync();
        var second = await CreateSecondAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var category = await CreateCategoryAsync($"Groceries-{marker}", CategoryType.Expense, null, null);

        await CreateExpenseAsync(first.Id, -10m, $"First-{marker}", new DateOnly(2025, 7, 5), category.Id);
        await CreateExpenseAsync(second.Id, -90m, $"Second-{marker}", new DateOnly(2025, 7, 6), category.Id);

        var result = await GetBreakdownAsync(month: 7, year: 2025, type: "Expense", accountId: first.Id);

        Assert.Equal(10m, result.Total);
    }

    [Theory]
    [InlineData("/api/summary/category-breakdown?currency=EUR&month=13&year=2025&type=Expense", HttpStatusCode.BadRequest)]
    [InlineData("/api/summary/category-breakdown?currency=EUR&month=5&year=2025&type=Transfer", HttpStatusCode.BadRequest)]
    [InlineData("/api/summary/category-breakdown?currency=XYZ&month=5&year=2025&type=Expense", HttpStatusCode.BadRequest)]
    [InlineData("/api/summary/category-breakdown?currency=EUR&month=5&year=2025&type=Expense", HttpStatusCode.OK)]
    public async Task GetCategoryBreakdown_ValidatesTheParameters(string url, HttpStatusCode expected)
    {
        AuthenticateAsRegularUser();

        var response = await Client.GetAsync(url, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task GetCategoryBreakdown_ReturnsUnauthorized_ForUnauthenticatedUser()
    {
        AuthenticateWithToken(string.Empty);

        var response = await Client.GetAsync(
            "/api/summary/category-breakdown?currency=EUR&month=5&year=2025&type=Expense",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<GetCategoryBreakdownResult> GetBreakdownAsync(
        int month,
        int year,
        string type,
        Guid? accountId = null)
    {
        var url = $"/api/summary/category-breakdown?currency=EUR&month={month}&year={year}&type={type}";
        if (accountId.HasValue)
        {
            url += $"&accountId={accountId.Value}";
        }

        var response = await Client.GetAsync(url, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await ReadJsonAsync<GetCategoryBreakdownResult>(response.Content);
        Assert.NotNull(result);

        return result!;
    }

    private async Task<CategoryDto> CreateCategoryAsync(
        string name,
        CategoryType type,
        Guid? parentId,
        string? color)
    {
        var response = await Client.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryCommand(name, type, parentId, color),
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var category = await ReadJsonAsync<CategoryDto>(response.Content);
        Assert.NotNull(category);

        return category!;
    }

    private Task CreateExpenseAsync(
        Guid accountId,
        decimal amount,
        string description,
        DateOnly date,
        Guid? categoryId)
    {
        return CreateTransactionWithCategoryAsync(accountId, amount, TransactionType.Expense, description, date, categoryId);
    }

    private Task CreateIncomeAsync(
        Guid accountId,
        decimal amount,
        string description,
        DateOnly date,
        Guid? categoryId)
    {
        return CreateTransactionWithCategoryAsync(accountId, amount, TransactionType.Income, description, date, categoryId);
    }

    private async Task CreateTransactionWithCategoryAsync(
        Guid accountId,
        decimal amount,
        TransactionType type,
        string description,
        DateOnly date,
        Guid? categoryId)
    {
        var response = await Client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionCommand(date, description, amount, type, accountId, categoryId),
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
    }
}
