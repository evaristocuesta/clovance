using System.Net;
using System.Net.Http.Json;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Categories;
using Clovance.ApiService.Features.Categories.ReorderCategories;
using Clovance.ApiService.Features.Transactions;
using Clovance.ApiService.Features.Transactions.CreateTransaction;
using Clovance.ApiService.Shared;

namespace Clovance.IntegrationTests.Features.Categories;

public class CategoryEndpointTests : CategoryIntegrationTestBase
{
    public CategoryEndpointTests(AspireFixture fixture) : base(fixture)
    {
    }

    [Fact]
    public async Task CreateCategory_AsAdmin_ReturnsTheCreatedCategory()
    {
        AuthenticateAsAdminUser();

        var name = $"Groceries-{Guid.CreateVersion7()}";
        var category = await CreateCategoryAsync(name, CategoryType.Expense, color: "#22C55E");

        Assert.Equal(name, category.Name);
        Assert.Equal(CategoryType.Expense, category.Type);
        Assert.Equal("#22C55E", category.Color);
        Assert.False(category.IsArchived);
    }

    [Fact]
    public async Task CreateCategory_AsRegularUser_ReturnsForbidden()
    {
        AuthenticateAsRegularUser();

        var response = await Client.PostAsJsonAsync(
            "/api/categories",
            new { name = "Groceries", type = CategoryType.Expense },
            TestContext.Current.CancellationToken);

        AssertStatusCode(HttpStatusCode.Forbidden, response);
    }

    [Fact]
    public async Task CreateCategory_WithoutToken_ReturnsUnauthorized()
    {
        Client.DefaultRequestHeaders.Authorization = null;

        var response = await Client.PostAsJsonAsync(
            "/api/categories",
            new { name = "Groceries", type = CategoryType.Expense },
            TestContext.Current.CancellationToken);

        AssertStatusCode(HttpStatusCode.Unauthorized, response);
    }

    [Fact]
    public async Task CreateCategory_WhenSiblingNameAlreadyExists_ReturnsConflict()
    {
        AuthenticateAsAdminUser();
        var name = $"Dupe-{Guid.CreateVersion7()}";
        await CreateCategoryAsync(name);

        var response = await Client.PostAsJsonAsync(
            "/api/categories",
            new { name = name.ToLowerInvariant(), type = CategoryType.Expense },
            TestContext.Current.CancellationToken);

        AssertStatusCode(HttpStatusCode.Conflict, response);
        Assert.Equal(
            ErrorCodes.Categories.CategoryNameDuplicate,
            await GetErrorCodeAsync(response));
    }

    [Fact]
    public async Task GetCategories_ReturnsParentNameAndUsageCount()
    {
        AuthenticateAsAdminUser();

        var parentName = $"Everyday-{Guid.CreateVersion7()}";
        var childName = $"Groceries-{Guid.CreateVersion7()}";
        var parent = await CreateCategoryAsync(parentName);
        var child = await CreateCategoryAsync(childName, parentId: parent.Id);

        var account = await CreateAccountAsync();
        await CreateExpenseAsync(account.Id, child.Id);

        var categories = await GetCategoriesAsync();

        var childDto = Assert.Single(categories, c => c.Id == child.Id);
        Assert.Equal(parent.Id, childDto.ParentId);
        Assert.Equal(parentName, childDto.ParentName);
        Assert.Equal(1, childDto.UsageCount);
    }

    [Fact]
    public async Task UpdateCategory_ChangesTheName()
    {
        AuthenticateAsAdminUser();
        var category = await CreateCategoryAsync($"Groceries-{Guid.CreateVersion7()}");

        var response = await Client.PutAsJsonAsync(
            $"/api/categories/{category.Id}",
            new
            {
                name = "Food",
                parentId = (Guid?)null,
                color = "#22C55E",
                version = category.Version
            },
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var updated = await ReadJsonAsync<CategoryDto>(response.Content);
        Assert.NotNull(updated);
        Assert.Equal("Food", updated!.Name);
    }

    [Fact]
    public async Task ReorderCategories_UpdatesTheOrder()
    {
        AuthenticateAsAdminUser();
        var first = await CreateCategoryAsync($"Groceries-{Guid.CreateVersion7()}");
        var second = await CreateCategoryAsync($"Transport-{Guid.CreateVersion7()}");

        var response = await Client.PutAsJsonAsync(
            "/api/categories/reorder",
            new ReorderCategoriesCommand(
            [
                new CategoryOrderItem(first.Id, 3),
                new CategoryOrderItem(second.Id, 1)
            ]),
            TestContext.Current.CancellationToken);

        AssertStatusCode(HttpStatusCode.NoContent, response);

        var categories = await GetCategoriesAsync();
        Assert.Equal(3, Assert.Single(categories, c => c.Id == first.Id).SortOrder);
        Assert.Equal(1, Assert.Single(categories, c => c.Id == second.Id).SortOrder);
    }

    [Fact]
    public async Task ArchiveCategory_WhenItHasActiveChildren_ReturnsConflict()
    {
        AuthenticateAsAdminUser();
        var parent = await CreateCategoryAsync($"Everyday-{Guid.CreateVersion7()}");
        await CreateCategoryAsync($"Groceries-{Guid.CreateVersion7()}", parentId: parent.Id);

        var response = await Client.DeleteAsync(
            $"/api/categories/{parent.Id}",
            TestContext.Current.CancellationToken);

        AssertStatusCode(HttpStatusCode.Conflict, response);
        Assert.Equal(ErrorCodes.Categories.CategoryHasChildren, await GetErrorCodeAsync(response));
    }

    [Fact]
    public async Task ArchiveCategory_WhenItIsInUse_RequiresAReassignmentTarget()
    {
        AuthenticateAsAdminUser();
        var category = await CreateCategoryAsync($"Groceries-{Guid.CreateVersion7()}");
        var targetName = $"Food-{Guid.CreateVersion7()}";
        var target = await CreateCategoryAsync(targetName);
        var account = await CreateAccountAsync();
        var transaction = await CreateExpenseAsync(account.Id, category.Id);

        var conflict = await Client.DeleteAsync(
            $"/api/categories/{category.Id}",
            TestContext.Current.CancellationToken);

        AssertStatusCode(HttpStatusCode.Conflict, conflict);
        Assert.Equal(ErrorCodes.Categories.CategoryInUse, await GetErrorCodeAsync(conflict));

        var reassigned = await Client.DeleteAsync(
            $"/api/categories/{category.Id}?reassignTo={target.Id}",
            TestContext.Current.CancellationToken);

        AssertStatusCode(HttpStatusCode.NoContent, reassigned);

        var response = await Client.GetAsync(
            $"/api/transactions/{transaction.Id}",
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var updated = await ReadJsonAsync<TransactionDto>(response.Content);
        Assert.Equal(target.Id, updated!.CategoryId);
        Assert.Equal(targetName, updated.CategoryName);

        var categories = await GetCategoriesAsync(includeArchived: true);
        Assert.True(Assert.Single(categories, c => c.Id == category.Id).IsArchived);
    }

    [Fact]
    public async Task RestoreCategory_RestoresAnArchivedCategory()
    {
        AuthenticateAsAdminUser();
        var category = await CreateCategoryAsync($"Groceries-{Guid.CreateVersion7()}");

        var archived = await Client.DeleteAsync(
            $"/api/categories/{category.Id}",
            TestContext.Current.CancellationToken);
        AssertStatusCode(HttpStatusCode.NoContent, archived);

        var restore = await Client.PostAsync(
            $"/api/categories/{category.Id}/restore",
            content: null,
            TestContext.Current.CancellationToken);

        AssertStatusCode(HttpStatusCode.NoContent, restore);

        var categories = await GetCategoriesAsync();
        Assert.False(Assert.Single(categories, c => c.Id == category.Id).IsArchived);
    }

    [Fact]
    public async Task Setup_SeedsTheCategoryTree()
    {
        await EnsureAdminReadyAsync();

        var categories = await GetCategoriesAsync();

        Assert.True(categories.Count >= 26);
        Assert.Contains(categories, c => c.Type == CategoryType.Expense && c.Name == "Supermercado");
        Assert.Contains(categories, c => c.Type == CategoryType.Income && c.Name == "Salario");
    }

    private async Task<TransactionDto> CreateExpenseAsync(Guid accountId, Guid? categoryId)
    {
        var command = new CreateTransactionCommand(
            Date: DateOnly.FromDateTime(DateTime.UtcNow),
            Description: "Groceries",
            Amount: -20m,
            Type: TransactionType.Expense,
            AccountId: accountId,
            CategoryId: categoryId);

        var response = await Client.PostAsJsonAsync(
            "/api/transactions",
            command,
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var transaction = await ReadJsonAsync<TransactionDto>(response.Content);
        Assert.NotNull(transaction);

        return transaction!;
    }
}
