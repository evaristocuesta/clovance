using System.Net.Http.Json;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Transactions;
using Clovance.ApiService.Features.Transactions.GetTransactions;
using Clovance.ApiService.Features.Transactions.UpdateTransaction;
using Microsoft.AspNetCore.Mvc;

namespace Clovance.IntegrationTests.Features.Transactions;

public class UpdateTransactionEndpointTests : TransactionIntegrationTestBase
{
    public UpdateTransactionEndpointTests(AspireFixture fixture) : base(fixture)
    {
    }

    [Fact]
    public async Task UpdateTransactionEndpoint_ReturnsUpdatedTransaction()
    {
        AuthenticateAsRegularUser();
        var firstAccount = await CreateAssetAccountAsync();
        var secondAccount = await CreateSecondAssetAccountAsync();
        var created = await CreateTransactionAsync(firstAccount.Id, 120m, description: "Salary");

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{created.Id}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "Updated salary", 300m, TransactionType.Income, secondAccount.Id, created.Version),
            TestContext.Current.CancellationToken);
        var transaction = await ReadJsonAsync<TransactionDto>(response.Content);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(transaction);
        Assert.Equal("Updated salary", transaction!.Description);
        Assert.Equal(300m, transaction.Amount);
        Assert.Equal(secondAccount.Id, transaction.AccountId);
    }

    [Fact]
    public async Task UpdateTransactionEndpoint_ReturnsConflict_ForStaleVersion()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAssetAccountAsync();
        var created = await CreateTransactionAsync(account.Id, 120m, description: "Salary");

        // The version the client read before editing. The first update saves and bumps xmin,
        // so reusing it models a second tab saving on top of data it no longer reflects.
        var staleVersion = created.Version;

        var firstUpdate = await Client.PutAsJsonAsync(
            $"/api/transactions/{created.Id}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "First update", 300m, TransactionType.Income, account.Id, staleVersion),
            TestContext.Current.CancellationToken);
        Assert.Equal(System.Net.HttpStatusCode.OK, firstUpdate.StatusCode);

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{created.Id}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "Second update", 400m, TransactionType.Income, account.Id, staleVersion),
            TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("common.stale_data", problem?.Extensions["errorCode"]?.ToString());
    }

    [Fact]
    public async Task UpdateTransactionEndpoint_ReturnsNotFound_ForNonExistentTransaction()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAssetAccountAsync();

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{Guid.CreateVersion7()}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "Updated salary", 300m, TransactionType.Income, account.Id, 0),
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTransactionEndpoint_ReturnsBadRequest_ForInvalidRequest()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAssetAccountAsync();
        var created = await CreateTransactionAsync(account.Id, 120m, description: "Salary");

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{created.Id}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), string.Empty, 300m, TransactionType.Income, account.Id, created.Version),
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTransactionEndpoint_ReturnsUnauthorized_ForUnauthenticatedUser()
    {
        AuthenticateWithToken(string.Empty);

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{Guid.CreateVersion7()}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "Updated salary", 300m, TransactionType.Income, Guid.CreateVersion7(), 0),
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTransactionEndpoint_ReturnsBadRequest_ForTransferLegAndLeavesBothLegsUntouched()
    {
        AuthenticateAsRegularUser();
        var firstAccount = await CreateAssetAccountAsync();
        var secondAccount = await CreateSecondAssetAccountAsync();
        var transfer = await CreateTransferAsync(firstAccount.Id, secondAccount.Id, amount: 100m);
        var from = transfer.FromTransaction;

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{from.Id}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "Converted", -100m, TransactionType.Expense, firstAccount.Id, from.Version),
            TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("transactions.type.invalid", problem?.Extensions["errorCode"]?.ToString());

        var storedFrom = await GetTransactionAsync(from.Id);
        Assert.Equal(TransactionType.Transfer, storedFrom.Type);
        Assert.Equal(-100m, storedFrom.Amount);
        Assert.Equal("Transfer", storedFrom.Description);

        var storedTo = await GetTransactionAsync(transfer.ToTransaction.Id);
        Assert.Equal(TransactionType.Transfer, storedTo.Type);
        Assert.Equal(100m, storedTo.Amount);
    }

    [Fact]
    public async Task UpdateTransactionEndpoint_ReturnsBadRequest_WhenKeepingTheTransferType()
    {
        AuthenticateAsRegularUser();
        var firstAccount = await CreateAssetAccountAsync();
        var secondAccount = await CreateSecondAssetAccountAsync();
        var transfer = await CreateTransferAsync(firstAccount.Id, secondAccount.Id, amount: 100m);
        var from = transfer.FromTransaction;

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{from.Id}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "Transfer", -100m, TransactionType.Transfer, firstAccount.Id, from.Version),
            TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("transactions.type.invalid", problem?.Extensions["errorCode"]?.ToString());
    }

    [Fact]
    public async Task UpdateTransactionEndpoint_ReturnsBadRequest_ForLoanPaymentLeg()
    {
        AuthenticateAsRegularUser();
        var assetAccount = await CreateAssetAccountAsync();
        var liabilityAccount = await CreateLiabilityAccountAsync();
        var payment = await CreateLoanPaymentAsync(assetAccount.Id, liabilityAccount.Id, amount: 500m, principalAmount: 200m);
        var from = payment.FromTransaction;

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{from.Id}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "Converted", -500m, TransactionType.Expense, assetAccount.Id, from.Version),
            TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("transactions.type.invalid", problem?.Extensions["errorCode"]?.ToString());

        var storedTo = await GetTransactionAsync(payment.ToTransaction.Id);
        Assert.Equal(TransactionType.LoanPayment, storedTo.Type);
        Assert.Equal(payment.ToTransaction.Amount, storedTo.Amount);
    }

    [Theory]
    [InlineData(TransactionType.Transfer)]
    [InlineData(TransactionType.LoanPayment)]
    public async Task UpdateTransactionEndpoint_ReturnsBadRequest_ForRequestedPairTypes(TransactionType requestedType)
    {
        AuthenticateAsRegularUser();
        var account = await CreateAssetAccountAsync();
        var created = await CreateTransactionAsync(account.Id, 120m, description: "Salary");

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{created.Id}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "Converted", 120m, requestedType, account.Id, created.Version),
            TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("transactions.type.invalid", problem?.Extensions["errorCode"]?.ToString());

        var stored = await GetTransactionAsync(created.Id);
        Assert.Equal(TransactionType.Income, stored.Type);
        Assert.Equal(120m, stored.Amount);
    }

    [Fact]
    public async Task UpdateTransactionEndpoint_ReturnsBadRequest_WhenTurningAnExpenseIntoAnOpeningBalance()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAssetAccountAsync();
        var expense = await CreateTransactionAsync(account.Id, -50m, TransactionType.Expense, "Dinner");

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{expense.Id}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "Converted", -50m, TransactionType.OpeningBalance, account.Id, expense.Version),
            TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("transactions.type.transition_not_allowed", problem?.Extensions["errorCode"]?.ToString());

        var stored = await GetTransactionAsync(expense.Id);
        Assert.Equal(TransactionType.Expense, stored.Type);
        Assert.Equal(-50m, stored.Amount);
        Assert.Equal("Dinner", stored.Description);
    }

    [Fact]
    public async Task UpdateTransactionEndpoint_ReturnsBadRequest_WhenTurningAnOpeningBalanceIntoAnExpense()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAccountAsync(openingBalance: 500m);
        var openingBalance = await GetOpeningBalanceAsync(account.Id);

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{openingBalance.Id}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "Converted", -500m, TransactionType.Expense, account.Id, openingBalance.Version),
            TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("transactions.type.transition_not_allowed", problem?.Extensions["errorCode"]?.ToString());

        var stored = await GetTransactionAsync(openingBalance.Id);
        Assert.Equal(TransactionType.OpeningBalance, stored.Type);
        Assert.Equal(500m, stored.Amount);
    }

    [Fact]
    public async Task UpdateTransactionEndpoint_UpdatesAnOpeningBalance()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAccountAsync(openingBalance: 500m);
        var openingBalance = await GetOpeningBalanceAsync(account.Id);

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{openingBalance.Id}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "Corrected opening balance", 450m, TransactionType.OpeningBalance, account.Id, openingBalance.Version),
            TestContext.Current.CancellationToken);
        var transaction = await ReadJsonAsync<TransactionDto>(response.Content);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(transaction);
        Assert.Equal(TransactionType.OpeningBalance, transaction!.Type);
        Assert.Equal(450m, transaction.Amount);
        Assert.Equal("Corrected opening balance", transaction.Description);
    }

    [Fact]
    public async Task UpdateTransactionEndpoint_FlipsIncomeToExpense()
    {
        AuthenticateAsRegularUser();
        var account = await CreateAssetAccountAsync();
        var created = await CreateTransactionAsync(account.Id, 120m, description: "Wrongly typed");

        var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{created.Id}",
            new UpdateTransactionRequest(new DateOnly(2025, 2, 5), "Wrongly typed", -120m, TransactionType.Expense, account.Id, created.Version),
            TestContext.Current.CancellationToken);
        var transaction = await ReadJsonAsync<TransactionDto>(response.Content);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(transaction);
        Assert.Equal(TransactionType.Expense, transaction!.Type);
        Assert.Equal(-120m, transaction.Amount);
    }

    private async Task<TransactionDto> GetTransactionAsync(Guid id)
    {
        var response = await Client.GetAsync($"/api/transactions/{id}", TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var transaction = await ReadJsonAsync<TransactionDto>(response.Content);
        Assert.NotNull(transaction);

        return transaction!;
    }

    private async Task<TransactionDto> GetOpeningBalanceAsync(Guid accountId)
    {
        var response = await Client.GetAsync(
            $"/api/transactions?accountId={accountId}&pageSize=10",
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var page = await ReadJsonAsync<GetTransactionsPageResponse>(response.Content);
        Assert.NotNull(page);

        return page!.Items.Single(transaction => transaction.Type == TransactionType.OpeningBalance);
    }
}
