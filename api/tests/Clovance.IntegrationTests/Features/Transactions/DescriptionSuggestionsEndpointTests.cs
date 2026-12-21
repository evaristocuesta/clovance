using System.Net;
using System.Net.Http.Json;
using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Categories;
using Clovance.ApiService.Features.Categories.CreateCategory;
using Clovance.ApiService.Features.Transactions;
using Clovance.ApiService.Features.Transactions.CreateTransaction;
using Clovance.ApiService.Features.Transactions.DescriptionSuggestions;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clovance.IntegrationTests.Features.Transactions;

public class DescriptionSuggestionsEndpointTests : TransactionIntegrationTestBase
{
    public DescriptionSuggestionsEndpointTests(AspireFixture fixture) : base(fixture)
    {
    }

    [Fact]
    public async Task GetSuggestions_ReturnsLatestSpellingOrderedByMostRecentUse()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");

        await CreateTransactionAsync(
            account.Id, 100m, TransactionType.Income, $"Mercadona-{marker}", new DateOnly(2026, 1, 1));
        await CreateTransactionAsync(
            account.Id, -20m, TransactionType.Expense, $"mercadona-{marker}", new DateOnly(2026, 1, 10));
        await CreateTransactionAsync(
            account.Id, -30m, TransactionType.Expense, $"Mercadona-{marker}", new DateOnly(2026, 1, 20));
        await CreateTransactionAsync(
            account.Id, -15m, TransactionType.Expense, $"Mercado-{marker}", new DateOnly(2026, 1, 15));

        var suggestions = await GetSuggestionsAsync(marker);

        Assert.Equal(2, suggestions.Count);
        Assert.Equal($"Mercadona-{marker}", suggestions[0].Description);
        Assert.Equal(new DateOnly(2026, 1, 20), suggestions[0].LastUsed);
        Assert.Equal(3, suggestions[0].UsageCount);
        Assert.Equal($"Mercado-{marker}", suggestions[1].Description);
    }

    [Fact]
    public async Task GetSuggestions_IgnoresAccentsInTheSearchText()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");

        await CreateTransactionAsync(
            account.Id, -20m, TransactionType.Expense, $"Café-{marker}", new DateOnly(2026, 7, 1));

        var accented = await GetSuggestionsAsync($"café-{marker}");
        var unaccented = await GetSuggestionsAsync($"cafe-{marker}");

        Assert.Equal($"Café-{marker}", Assert.Single(accented).Description);
        Assert.Equal($"Café-{marker}", Assert.Single(unaccented).Description);
    }

    [Fact]
    public async Task GetSuggestions_GroupsDescriptionsThatDifferOnlyByAccents()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");

        await CreateTransactionAsync(
            account.Id, -20m, TransactionType.Expense, $"Café-{marker}", new DateOnly(2026, 8, 1));
        await CreateTransactionAsync(
            account.Id, -20m, TransactionType.Expense, $"cafe-{marker}", new DateOnly(2026, 8, 10));

        var suggestions = await GetSuggestionsAsync($"cafe-{marker}");

        var suggestion = Assert.Single(suggestions);
        Assert.Equal($"cafe-{marker}", suggestion.Description);
        Assert.Equal(new DateOnly(2026, 8, 10), suggestion.LastUsed);
        Assert.Equal(2, suggestion.UsageCount);
    }

    [Fact]
    public async Task GetSuggestions_WithoutType_ReturnsOnlyIncomeAndExpenseDescriptions()
    {
        AuthenticateAsRegularUser();
        var marker = Guid.CreateVersion7().ToString("N");
        var account = await CreateAccountAsync(
            $"Asset-{marker}",
            AccountType.Checking,
            "EUR",
            openingBalance: 500m,
            openingDate: new DateOnly(2026, 1, 1),
            openingDescription: $"Opening-{marker}");
        var savings = await CreateSecondAssetAccountAsync();
        var loan = await CreateLiabilityAccountAsync();

        await CreateTransactionAsync(
            account.Id, -50m, TransactionType.Expense, $"Expense-{marker}", new DateOnly(2026, 2, 1));
        await CreateTransferAsync(
            account.Id, savings.Id, 100m, $"Transfer-{marker}", new DateOnly(2026, 2, 2));
        await CreateLoanPaymentAsync(
            account.Id, loan.Id, 200m, 100m, $"Loan-{marker}", new DateOnly(2026, 2, 3));

        var suggestions = await GetSuggestionsAsync(marker);

        var suggestion = Assert.Single(suggestions);
        Assert.Equal($"Expense-{marker}", suggestion.Description);
    }

    [Fact]
    public async Task GetSuggestions_WithIncludeAllTypes_ReturnsDescriptionsFromEveryTransactionType()
    {
        AuthenticateAsAdminUser();
        var marker = Guid.CreateVersion7().ToString("N");
        var account = await CreateAccountAsync(
            $"Asset-{marker}",
            AccountType.Checking,
            "EUR",
            openingBalance: 500m,
            openingDate: new DateOnly(2026, 1, 1),
            openingDescription: $"Opening-{marker}");
        var savings = await CreateSecondAssetAccountAsync();
        var loan = await CreateLiabilityAccountAsync();
        var expenseDescription = $"Expense-{marker}";
        var transferDescription = $"Transfer-{marker}";
        var loanDescription = $"Loan-{marker}";

        await CreateTransactionAsync(
            account.Id, -50m, TransactionType.Expense, expenseDescription, new DateOnly(2026, 2, 1));
        await CreateTransferAsync(
            account.Id, savings.Id, 100m, transferDescription, new DateOnly(2026, 2, 2));
        await CreateLoanPaymentAsync(
            account.Id, loan.Id, 200m, 100m, loanDescription, new DateOnly(2026, 2, 3));

        var suggestions = await GetSuggestionsAsync(marker, includeAllTypes: true);

        Assert.Equal(4, suggestions.Count);
        Assert.Contains(suggestions, suggestion => suggestion.Description == $"Opening-{marker}");
        Assert.Contains(suggestions, suggestion => suggestion.Description == expenseDescription);
        Assert.Contains(suggestions, suggestion => suggestion.Description == transferDescription);
        Assert.Contains(suggestions, suggestion => suggestion.Description == loanDescription);
    }

    [Fact]
    public async Task GetSuggestions_WhenTypeIsTransferOrLoanPayment_ReturnsThatTypeOnly()
    {
        AuthenticateAsRegularUser();
        var marker = Guid.CreateVersion7().ToString("N");
        var account = await CreateAssetAccountAsync();
        var savings = await CreateSecondAssetAccountAsync();
        var loan = await CreateLiabilityAccountAsync();
        var transferDescription = $"Transfer-{marker}";
        var loanDescription = $"Loan-{marker}";

        await CreateTransferAsync(
            account.Id, savings.Id, 100m, transferDescription, new DateOnly(2026, 5, 1));
        await CreateLoanPaymentAsync(
            account.Id, loan.Id, 200m, 100m, loanDescription, new DateOnly(2026, 5, 2));

        var transfers = await GetSuggestionsAsync(marker, TransactionType.Transfer);
        var loanPayments = await GetSuggestionsAsync(marker, TransactionType.LoanPayment);
        var withoutType = await GetSuggestionsAsync(marker);

        var transfer = Assert.Single(transfers);
        Assert.Equal(transferDescription, transfer.Description);
        Assert.Equal(new DateOnly(2026, 5, 1), transfer.LastUsed);
        // A transfer is stored as a pair of legs sharing the same description.
        Assert.Equal(2, transfer.UsageCount);

        var loanPayment = Assert.Single(loanPayments);
        Assert.Equal(loanDescription, loanPayment.Description);
        Assert.Equal(2, loanPayment.UsageCount);

        Assert.Empty(withoutType);
    }

    [Fact]
    public async Task GetSuggestions_WhenTypeIsOpeningBalance_ReturnsEmpty()
    {
        AuthenticateAsRegularUser();
        var marker = Guid.CreateVersion7().ToString("N");

        await CreateAccountAsync(
            $"Asset-{marker}",
            AccountType.Checking,
            "EUR",
            openingBalance: 500m,
            openingDate: new DateOnly(2026, 6, 1),
            openingDescription: $"Opening-{marker}");

        var suggestions = await GetSuggestionsAsync(marker, TransactionType.OpeningBalance);

        Assert.Empty(suggestions);
    }

    [Fact]
    public async Task GetSuggestions_WhenTypeIsProvided_CountsOnlyThatType()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var description = $"Refund-{marker}";

        await CreateTransactionAsync(
            account.Id, 75m, TransactionType.Income, description, new DateOnly(2026, 3, 1));
        await CreateTransactionAsync(
            account.Id, -25m, TransactionType.Expense, description, new DateOnly(2026, 3, 2));

        var all = await GetSuggestionsAsync(marker);
        var expenses = await GetSuggestionsAsync(marker, TransactionType.Expense);
        var incomes = await GetSuggestionsAsync(marker, TransactionType.Income);

        var allSuggestion = Assert.Single(all);
        Assert.Equal(2, allSuggestion.UsageCount);
        Assert.Equal(new DateOnly(2026, 3, 2), allSuggestion.LastUsed);

        var expenseSuggestion = Assert.Single(expenses);
        Assert.Equal(1, expenseSuggestion.UsageCount);
        Assert.Equal(new DateOnly(2026, 3, 2), expenseSuggestion.LastUsed);

        var incomeSuggestion = Assert.Single(incomes);
        Assert.Equal(1, incomeSuggestion.UsageCount);
        Assert.Equal(new DateOnly(2026, 3, 1), incomeSuggestion.LastUsed);
    }

    [Fact]
    public async Task GetSuggestions_TreatsLikeWildcardsAsLiteralCharacters()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var percentDescription = $"Discount-{marker}-10%";
        var percentLookalike = $"Discount-{marker}-10X";
        var underscoreDescription = $"Invoice-{marker}_2026";
        var underscoreLookalike = $"Invoice-{marker}A2026";

        await CreateTransactionAsync(account.Id, -10m, TransactionType.Expense, percentDescription);
        await CreateTransactionAsync(account.Id, -10m, TransactionType.Expense, percentLookalike);
        await CreateTransactionAsync(account.Id, -10m, TransactionType.Expense, underscoreDescription);
        await CreateTransactionAsync(account.Id, -10m, TransactionType.Expense, underscoreLookalike);

        var percentSuggestions = await GetSuggestionsAsync($"{marker}-10%");
        var underscoreSuggestions = await GetSuggestionsAsync($"{marker}_2026");

        var percentSuggestion = Assert.Single(percentSuggestions);
        Assert.Equal(percentDescription, percentSuggestion.Description);

        var underscoreSuggestion = Assert.Single(underscoreSuggestions);
        Assert.Equal(underscoreDescription, underscoreSuggestion.Description);
    }

    [Fact]
    public async Task GetSuggestions_HonorsTheLimit()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");

        await CreateTransactionAsync(
            account.Id, -10m, TransactionType.Expense, $"Alpha-{marker}", new DateOnly(2026, 4, 1));
        await CreateTransactionAsync(
            account.Id, -10m, TransactionType.Expense, $"Beta-{marker}", new DateOnly(2026, 4, 3));
        await CreateTransactionAsync(
            account.Id, -10m, TransactionType.Expense, $"Gamma-{marker}", new DateOnly(2026, 4, 2));

        var suggestions = await GetSuggestionsAsync(marker, limit: 2);

        Assert.Equal(2, suggestions.Count);
        Assert.Equal($"Beta-{marker}", suggestions[0].Description);
        Assert.Equal($"Gamma-{marker}", suggestions[1].Description);
    }

    [Theory]
    [InlineData("query=a")]
    [InlineData("type=Expense")] // missing query string
    [InlineData("query=merc&limit=0")]
    [InlineData("query=merc&limit=21")]
    [InlineData("query=merc&type=NotAType")]
    [InlineData("query=merc&type=Expense&includeAllTypes=true")]
    public async Task GetSuggestions_ReturnsBadRequest_ForInvalidParameters(string queryString)
    {
        AuthenticateAsRegularUser();

        var response = await Client.GetAsync(
            $"/api/transactions/description-suggestions?{queryString}",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetSuggestions_ReturnsUnauthorized_ForUnauthenticatedUser()
    {
        AuthenticateWithToken(string.Empty);

        var response = await Client.GetAsync(
            "/api/transactions/description-suggestions?query=merc",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<List<DescriptionSuggestionDto>> GetSuggestionsAsync(
        string query,
        TransactionType? type = null,
        int? limit = null,
        bool? includeAllTypes = null)
    {
        var url = $"/api/transactions/description-suggestions?query={Uri.EscapeDataString(query)}";

        if (type.HasValue)
        {
            url += $"&type={type.Value}";
        }

        if (includeAllTypes.HasValue)
        {
            url += $"&includeAllTypes={includeAllTypes.Value}";
        }

        if (limit.HasValue)
        {
            url += $"&limit={limit.Value}";
        }

        var response = await Client.GetAsync(url, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var suggestions = await ReadJsonAsync<List<DescriptionSuggestionDto>>(response.Content);
        Assert.NotNull(suggestions);

        return suggestions!;
    }

    [Fact]
    public async Task GetSuggestions_ReturnsTheCategoryOfTheLatestCategorizedTransaction()
    {
        AuthenticateAsAdminUser();
        var account = await CreateAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var description = $"Mercadona-{marker}";
        var category = await CreateCategoryAsync($"Groceries-{marker}", CategoryType.Expense);

        // Older but categorized.
        await CreateCategorizedTransactionAsync(
            account.Id, -20m, TransactionType.Expense, description, new DateOnly(2026, 1, 10), category.Id);

        // Newer but uncategorized: the suggestion's date must come from this row, while the
        // category must come from the latest categorized one.
        await CreateTransactionAsync(
            account.Id, -30m, TransactionType.Expense, description, new DateOnly(2026, 1, 20));

        var suggestion = Assert.Single(await GetSuggestionsAsync(marker));

        Assert.Equal(description, suggestion.Description);
        Assert.Equal(new DateOnly(2026, 1, 20), suggestion.LastUsed);
        Assert.Equal(category.Id, suggestion.CategoryId);
        Assert.Equal(category.Name, suggestion.CategoryName);
        Assert.Equal(category.Color, suggestion.CategoryColor);
    }

    [Fact]
    public async Task GetSuggestions_ReturnsTheInheritedColorForAChildCategory()
    {
        AuthenticateAsAdminUser();
        var account = await CreateAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var description = $"Mercadona-{marker}";

        var parentResponse = await Client.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryCommand($"Everyday-{marker}", CategoryType.Expense, null, "#22C55E"),
            TestContext.Current.CancellationToken);
        parentResponse.EnsureSuccessStatusCode();
        var parent = await ReadJsonAsync<CategoryDto>(parentResponse.Content);
        Assert.NotNull(parent);

        // Children inherit the parent's color, so the hint must not fall back to gray.
        var childResponse = await Client.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryCommand($"Groceries-{marker}", CategoryType.Expense, parent!.Id, null),
            TestContext.Current.CancellationToken);
        childResponse.EnsureSuccessStatusCode();
        var child = await ReadJsonAsync<CategoryDto>(childResponse.Content);
        Assert.NotNull(child);

        await CreateCategorizedTransactionAsync(
            account.Id, -20m, TransactionType.Expense, description, new DateOnly(2026, 4, 10), child!.Id);

        var suggestion = Assert.Single(await GetSuggestionsAsync(marker));

        Assert.Equal(child.Id, suggestion.CategoryId);
        Assert.Equal("#22C55E", suggestion.CategoryColor);
    }

    [Fact]
    public async Task GetSuggestions_WhenTheLatestCategoryIsArchived_ReturnsNullCategory()
    {
        AuthenticateAsAdminUser();
        var account = await CreateAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var description = $"Mercadona-{marker}";
        var category = await CreateCategoryAsync($"Groceries-{marker}", CategoryType.Expense);

        await CreateCategorizedTransactionAsync(
            account.Id, -20m, TransactionType.Expense, description, new DateOnly(2026, 2, 10), category.Id);
        await CreateTransactionAsync(
            account.Id, -30m, TransactionType.Expense, description, new DateOnly(2026, 2, 20));

        using (var scope = Services.CreateScope())
        {
            // The public archive flow reassigns the transactions, so a guarded state where
            // a row still points at an archived category can only be arranged directly.
            var dbContext = scope.ServiceProvider.GetRequiredService<ClovanceDbContext>();
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE categories SET is_deleted = true, deleted_at = now() WHERE id = {category.Id}",
                TestContext.Current.CancellationToken);
        }

        var suggestion = Assert.Single(await GetSuggestionsAsync(marker));

        Assert.Equal(description, suggestion.Description);
        Assert.Null(suggestion.CategoryId);
        Assert.Null(suggestion.CategoryName);
    }

    [Fact]
    public async Task GetSuggestions_RespectsTheTypeOfTheCategory()
    {
        AuthenticateAsAdminUser();
        var account = await CreateAssetAccountAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var description = $"Refund-{marker}";
        var incomeCategory = await CreateCategoryAsync($"Salary-{marker}", CategoryType.Income);

        await CreateCategorizedTransactionAsync(
            account.Id, 100m, TransactionType.Income, description, new DateOnly(2026, 3, 1), incomeCategory.Id);
        await CreateTransactionAsync(
            account.Id, -25m, TransactionType.Expense, description, new DateOnly(2026, 3, 2));

        var expenseSuggestion = Assert.Single(await GetSuggestionsAsync(marker, TransactionType.Expense));

        Assert.Null(expenseSuggestion.CategoryId);
    }

    private async Task<CategoryDto> CreateCategoryAsync(string name, CategoryType type)
    {
        var response = await Client.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryCommand(name, type, null, null),
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var category = await ReadJsonAsync<CategoryDto>(response.Content);
        Assert.NotNull(category);

        return category!;
    }

    private async Task<TransactionDto> CreateCategorizedTransactionAsync(
        Guid accountId,
        decimal amount,
        TransactionType type,
        string description,
        DateOnly date,
        Guid categoryId)
    {
        var response = await Client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionCommand(date, description, amount, type, accountId, categoryId),
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var transaction = await ReadJsonAsync<TransactionDto>(response.Content);
        Assert.NotNull(transaction);

        return transaction!;
    }
}
