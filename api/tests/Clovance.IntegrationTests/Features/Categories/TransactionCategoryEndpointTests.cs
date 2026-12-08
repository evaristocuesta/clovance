using System.Net;
using System.Net.Http.Json;
using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Transactions;
using Clovance.ApiService.Features.Transactions.CreateLoanPayment;
using Clovance.ApiService.Features.Transactions.CreateTransaction;
using Clovance.ApiService.Features.Transactions.GetTransactions;
using Clovance.ApiService.Shared;

namespace Clovance.IntegrationTests.Features.Categories;

public class TransactionCategoryEndpointTests : CategoryIntegrationTestBase
{
    public TransactionCategoryEndpointTests(AspireFixture fixture) : base(fixture)
    {
    }

    [Fact]
    public async Task CreateTransaction_WithMatchingCategory_ReturnsCategoryFields()
    {
        AuthenticateAsAdminUser();
        var account = await CreateAccountAsync(type: AccountType.Checking);
        var categoryName = $"Salary-{Guid.CreateVersion7()}";
        var category = await CreateCategoryAsync(categoryName, CategoryType.Income);

        var response = await Client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionCommand(
                DateOnly.FromDateTime(DateTime.UtcNow),
                "Salary",
                2500m,
                TransactionType.Income,
                account.Id,
                category.Id),
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var transaction = await ReadJsonAsync<TransactionDto>(response.Content);
        Assert.NotNull(transaction);
        Assert.Equal(category.Id, transaction!.CategoryId);
        Assert.Equal(categoryName, transaction.CategoryName);
    }

    [Fact]
    public async Task CreateTransaction_WithCategoryOfAnotherType_ReturnsBadRequest()
    {
        AuthenticateAsAdminUser();
        var account = await CreateAccountAsync(type: AccountType.Checking);
        var category = await CreateCategoryAsync($"Groceries-{Guid.CreateVersion7()}", CategoryType.Expense);

        var response = await Client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionCommand(
                DateOnly.FromDateTime(DateTime.UtcNow),
                "Salary",
                2500m,
                TransactionType.Income,
                account.Id,
                category.Id),
            TestContext.Current.CancellationToken);

        AssertStatusCode(HttpStatusCode.BadRequest, response);
        Assert.Equal(ErrorCodes.Categories.CategoryTypeMismatch, await GetErrorCodeAsync(response));
    }

    [Fact]
    public async Task GetTransactions_WithIncludeSubcategories_ReturnsParentAndChildren()
    {
        AuthenticateAsAdminUser();
        var account = await CreateAccountAsync(type: AccountType.Checking);
        var parent = await CreateCategoryAsync($"Everyday-{Guid.CreateVersion7()}");
        var child = await CreateCategoryAsync($"Groceries-{Guid.CreateVersion7()}", parentId: parent.Id);

        await CreateExpenseAsync(account.Id, "Parent expense", parent.Id);
        await CreateExpenseAsync(account.Id, "Child expense", child.Id);

        var response = await Client.GetAsync(
            $"/api/transactions?categoryId={parent.Id}&includeSubcategories=true&pageSize=200",
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var page = await ReadJsonAsync<GetTransactionsPageResponse>(response.Content);
        Assert.NotNull(page);
        Assert.Equal(2, page!.Items.Count);
        Assert.All(page.Items, item => Assert.Equal(parent.Id, item.ParentCategoryId ?? item.CategoryId));
    }

    [Fact]
    public async Task GetTransactions_WithoutIncludeSubcategories_ReturnsOnlyTheExactCategory()
    {
        AuthenticateAsAdminUser();
        var account = await CreateAccountAsync(type: AccountType.Checking);
        var parent = await CreateCategoryAsync($"Everyday-{Guid.CreateVersion7()}");
        var child = await CreateCategoryAsync($"Groceries-{Guid.CreateVersion7()}", parentId: parent.Id);

        await CreateExpenseAsync(account.Id, "Parent expense", parent.Id);
        await CreateExpenseAsync(account.Id, "Child expense", child.Id);

        var response = await Client.GetAsync(
            $"/api/transactions?categoryId={parent.Id}&pageSize=200",
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var page = await ReadJsonAsync<GetTransactionsPageResponse>(response.Content);
        Assert.NotNull(page);
        var item = Assert.Single(page!.Items);
        Assert.Equal(parent.Id, item.CategoryId);
    }

    [Fact]
    public async Task CreateLoanPayment_WithExpenseCategory_AssignsItToBothLegs()
    {
        AuthenticateAsAdminUser();
        var fromAccount = await CreateAccountAsync("Checking", AccountType.Checking);
        var toAccount = await CreateAccountAsync("Mortgage", AccountType.Mortgage);
        var category = await CreateCategoryAsync($"Rent-{Guid.CreateVersion7()}", CategoryType.Expense);

        var response = await Client.PostAsJsonAsync(
            "/api/transactions/loan-payment",
            new CreateLoanPaymentCommand(
                DateOnly.FromDateTime(DateTime.UtcNow),
                "Mortgage payment",
                500m,
                200m,
                fromAccount.Id,
                toAccount.Id,
                category.Id),
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await ReadJsonAsync<CreateLoanPaymentResult>(response.Content);
        Assert.NotNull(result);
        Assert.Equal(category.Id, result!.FromTransaction.CategoryId);
        Assert.Equal(category.Id, result.ToTransaction.CategoryId);
    }

    [Fact]
    public async Task CreateLoanPayment_ToCreditCardWithCategory_ReturnsBadRequest()
    {
        AuthenticateAsAdminUser();
        var fromAccount = await CreateAccountAsync("Checking", AccountType.Checking);
        var toAccount = await CreateAccountAsync("Credit card", AccountType.CreditCard);
        var category = await CreateCategoryAsync($"Rent-{Guid.CreateVersion7()}", CategoryType.Expense);

        var response = await Client.PostAsJsonAsync(
            "/api/transactions/loan-payment",
            new CreateLoanPaymentCommand(
                DateOnly.FromDateTime(DateTime.UtcNow),
                "Card bill",
                500m,
                200m,
                fromAccount.Id,
                toAccount.Id,
                category.Id),
            TestContext.Current.CancellationToken);

        AssertStatusCode(HttpStatusCode.BadRequest, response);
        Assert.Equal(
            ErrorCodes.Categories.CategoryNotAllowedForCreditCardPayment,
            await GetErrorCodeAsync(response));
    }

    private async Task<TransactionDto> CreateExpenseAsync(Guid accountId, string description, Guid categoryId)
    {
        var response = await Client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionCommand(
                DateOnly.FromDateTime(DateTime.UtcNow),
                description,
                -20m,
                TransactionType.Expense,
                accountId,
                categoryId),
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var transaction = await ReadJsonAsync<TransactionDto>(response.Content);
        Assert.NotNull(transaction);

        return transaction!;
    }
}
