using System.Net;
using System.Net.Http.Json;
using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.RecurringTransactions;
using Clovance.ApiService.Features.RecurringTransactions.CreateRecurringTransaction;
using Clovance.ApiService.Features.RecurringTransactions.UpdateRecurringTransaction;
using Clovance.ApiService.Shared;

namespace Clovance.IntegrationTests.Features.RecurringTransactions;

public class RecurringTransactionsEndpointTests : RecurringTransactionIntegrationTestBase
{
    public RecurringTransactionsEndpointTests(AspireFixture fixture) : base(fixture)
    {
    }

    [Fact]
    public async Task Create_WithPastStart_DoesNotBackfillAndGeneratesOnlyFromToday()
    {
        await AuthenticateAdminAsync();
        var account = await CreateAssetAccountAsync();
        var category = await CreateRecurringCategoryAsync(CategoryType.Expense);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var marker = $"recurring-{Guid.CreateVersion7():N}";

        var response = await Client.PostAsJsonAsync(
            "/api/recurring-transactions",
            new CreateRecurringTransactionCommand(
                TransactionType.Expense,
                $"No backfill {marker}",
                25m,
                null,
                account.Id,
                null,
                category.Id,
                RecurringFrequency.Daily,
                1,
                today.AddDays(-10),
                null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadRecurringAsync(response);

        Assert.Equal(RecurringTransactionStatus.Active, created.Status);
        Assert.Equal(today, created.LastGeneratedDate);
        Assert.Equal(today.AddDays(1), created.NextOccurrenceDate);
        Assert.Equal(25m, created.Amount);

        var transactions = await GetTransactionsByDescriptionAsync(marker);
        var generated = Assert.Single(transactions);
        Assert.Equal(TransactionType.Expense, generated.Type);
        Assert.Equal(-25m, generated.Amount.Value);
        Assert.Equal(today, generated.Date.Value);
        Assert.Equal(account.Id, generated.AccountId.Value);
        Assert.Equal(category.Id, generated.CategoryId?.Value);

        var fetched = await GetRecurringByIdAsync(created.Id);
        Assert.Equal(created.Id, fetched.Id);
        var list = await GetRecurringTransactionsAsync();
        Assert.Contains(list, rule => rule.Id == created.Id);
    }

    [Fact]
    public async Task Create_WithFutureStart_DoesNotGenerateTransactionsYet()
    {
        await AuthenticateAdminAsync();
        var account = await CreateAssetAccountAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = today.AddDays(5);
        var marker = $"future-{Guid.CreateVersion7():N}";

        var response = await Client.PostAsJsonAsync(
            "/api/recurring-transactions",
            new CreateRecurringTransactionCommand(
                TransactionType.Income,
                $"Future income {marker}",
                1000m,
                null,
                account.Id,
                null,
                null,
                RecurringFrequency.Monthly,
                1,
                start,
                null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadRecurringAsync(response);

        Assert.Equal(start, created.NextOccurrenceDate);
        Assert.Null(created.LastGeneratedDate);
        Assert.Equal(RecurringTransactionStatus.Active, created.Status);
        Assert.Empty(await GetTransactionsByDescriptionAsync(marker));
    }

    [Fact]
    public async Task Update_ChangesRuleAndRejectsStaleVersion()
    {
        await AuthenticateAdminAsync();
        var account = await CreateAssetAccountAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var marker = $"update-{Guid.CreateVersion7():N}";

        var createResponse = await Client.PostAsJsonAsync(
            "/api/recurring-transactions",
            new CreateRecurringTransactionCommand(
                TransactionType.Expense,
                $"Original {marker}",
                10m,
                null,
                account.Id,
                null,
                null,
                RecurringFrequency.Monthly,
                1,
                today.AddDays(3),
                null),
            TestContext.Current.CancellationToken);
        createResponse.EnsureSuccessStatusCode();
        var created = await ReadRecurringAsync(createResponse);

        var updateRequest = new UpdateRecurringTransactionRequest(
            TransactionType.Expense,
            $"Updated {marker}",
            15m,
            null,
            account.Id,
            null,
            null,
            RecurringFrequency.Weekly,
            2,
            today.AddDays(4),
            null,
            created.Version);

        var updateResponse = await Client.PutAsJsonAsync(
            $"/api/recurring-transactions/{created.Id}",
            updateRequest,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadRecurringAsync(updateResponse);
        Assert.Equal($"Updated {marker}", updated.Description);
        Assert.Equal(15m, updated.Amount);
        Assert.Equal(RecurringFrequency.Weekly, updated.Frequency);
        Assert.Equal(2, updated.Interval);
        Assert.NotEqual(created.Version, updated.Version);

        var staleResponse = await Client.PutAsJsonAsync(
            $"/api/recurring-transactions/{created.Id}",
            updateRequest,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, staleResponse.StatusCode);
        Assert.Equal(ErrorCodes.Common.StaleData, await GetErrorCodeAsync(staleResponse));
    }

    [Fact]
    public async Task PauseAndResume_TransitionTheRule()
    {
        await AuthenticateAdminAsync();
        var account = await CreateAssetAccountAsync();
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(4);

        var createResponse = await Client.PostAsJsonAsync(
            "/api/recurring-transactions",
            new CreateRecurringTransactionCommand(
                TransactionType.Income,
                $"Pause resume {Guid.CreateVersion7():N}",
                50m,
                null,
                account.Id,
                null,
                null,
                RecurringFrequency.Daily,
                1,
                start,
                null),
            TestContext.Current.CancellationToken);
        createResponse.EnsureSuccessStatusCode();
        var created = await ReadRecurringAsync(createResponse);

        var pauseResponse = await Client.PostAsync(
            $"/api/recurring-transactions/{created.Id}/pause",
            content: null,
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, pauseResponse.StatusCode);
        var paused = await ReadRecurringAsync(pauseResponse);
        Assert.Equal(RecurringTransactionStatus.Paused, paused.Status);
        Assert.Equal(start, paused.NextOccurrenceDate);

        var resumeResponse = await Client.PostAsync(
            $"/api/recurring-transactions/{created.Id}/resume",
            content: null,
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, resumeResponse.StatusCode);
        var resumed = await ReadRecurringAsync(resumeResponse);
        Assert.Equal(RecurringTransactionStatus.Active, resumed.Status);
        Assert.Equal(start, resumed.NextOccurrenceDate);
    }

    [Fact]
    public async Task Delete_RemovesRuleAndKeepsGeneratedTransactions()
    {
        await AuthenticateAdminAsync();
        var account = await CreateAssetAccountAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var marker = $"delete-{Guid.CreateVersion7():N}";

        var createResponse = await Client.PostAsJsonAsync(
            "/api/recurring-transactions",
            new CreateRecurringTransactionCommand(
                TransactionType.Expense,
                $"Delete keep history {marker}",
                12m,
                null,
                account.Id,
                null,
                null,
                RecurringFrequency.Daily,
                1,
                today,
                null),
            TestContext.Current.CancellationToken);
        createResponse.EnsureSuccessStatusCode();
        var created = await ReadRecurringAsync(createResponse);
        Assert.Equal(today, created.LastGeneratedDate);

        var deleteResponse = await Client.DeleteAsync(
            $"/api/recurring-transactions/{created.Id}",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await Client.GetAsync(
            $"/api/recurring-transactions/{created.Id}",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        Assert.Equal(ErrorCodes.RecurringTransactions.NotFound, await GetErrorCodeAsync(getResponse));

        var transactions = await GetTransactionsByDescriptionAsync(marker);
        Assert.Single(transactions);
        Assert.DoesNotContain(await GetRecurringTransactionsAsync(), rule => rule.Id == created.Id);
    }

    [Fact]
    public async Task Create_WithUnsupportedType_ReturnsTypeError()
    {
        await AuthenticateAdminAsync();

        var response = await Client.PostAsJsonAsync(
            "/api/recurring-transactions",
            new CreateRecurringTransactionCommand(
                TransactionType.OpeningBalance,
                "Opening",
                10m,
                null,
                Guid.CreateVersion7(),
                null,
                null,
                RecurringFrequency.Daily,
                1,
                new DateOnly(2026, 3, 1),
                null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ErrorCodes.Common.ValidationFailed, await GetErrorCodeAsync(response));
    }

    [Fact]
    public async Task Create_WithUnknownRule_ReturnsNotFoundOnRead()
    {
        await AuthenticateAdminAsync();

        var response = await Client.GetAsync(
            $"/api/recurring-transactions/{Guid.CreateVersion7()}",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ErrorCodes.RecurringTransactions.NotFound, await GetErrorCodeAsync(response));
    }
}
