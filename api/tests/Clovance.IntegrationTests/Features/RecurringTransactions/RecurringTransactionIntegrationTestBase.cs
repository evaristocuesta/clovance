using System.Net.Http.Json;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Categories;
using Clovance.ApiService.Features.Categories.CreateCategory;
using Clovance.ApiService.Features.RecurringTransactions;
using Clovance.ApiService.Infrastructure.Database;
using Clovance.IntegrationTests.Features.Transactions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clovance.IntegrationTests.Features.RecurringTransactions;

public abstract class RecurringTransactionIntegrationTestBase : TransactionIntegrationTestBase
{
    protected RecurringTransactionIntegrationTestBase(AspireFixture fixture) : base(fixture)
    {
    }

    protected async Task AuthenticateAdminAsync()
    {
        var (token, _) = await EnsureAdminReadyAsync();
        AuthenticateWithToken(token);
    }

    protected async Task<CategoryDto> CreateRecurringCategoryAsync(
        CategoryType type = CategoryType.Expense,
        Guid? parentId = null)
    {
        var command = new CreateCategoryCommand(
            Name: $"RecurringCategory-{Guid.CreateVersion7()}",
            Type: type,
            ParentId: parentId,
            Color: null);

        var response = await Client.PostAsJsonAsync(
            "/api/categories",
            command,
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        var category = await ReadJsonAsync<CategoryDto>(response.Content);
        Assert.NotNull(category);
        return category!;
    }

    protected async Task<RecurringTransactionDto> ReadRecurringAsync(HttpResponseMessage response)
    {
        var rule = await ReadJsonAsync<RecurringTransactionDto>(response.Content);
        Assert.NotNull(rule);
        return rule!;
    }

    protected async Task<List<RecurringTransactionDto>> GetRecurringTransactionsAsync()
    {
        var response = await Client.GetAsync(
            "/api/recurring-transactions",
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var rules = await ReadJsonAsync<List<RecurringTransactionDto>>(response.Content);
        Assert.NotNull(rules);
        return rules!;
    }

    protected async Task<List<Transaction>> GetTransactionsByDescriptionAsync(string marker)
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ClovanceDbContext>();
        var transactions = await dbContext
            .Transactions
            .AsNoTracking()
            .ToListAsync(TestContext.Current.CancellationToken);

        return transactions
            .Where(transaction => transaction.Description.Value.Contains(marker, StringComparison.Ordinal))
            .ToList();
    }

    protected async Task<RecurringTransactionDto> GetRecurringByIdAsync(Guid id)
    {
        var response = await Client.GetAsync(
            $"/api/recurring-transactions/{id}",
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return await ReadRecurringAsync(response);
    }

    protected static async Task<string?> GetErrorCodeAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            TestContext.Current.CancellationToken);

        return problem?.Extensions["errorCode"]?.ToString();
    }
}
