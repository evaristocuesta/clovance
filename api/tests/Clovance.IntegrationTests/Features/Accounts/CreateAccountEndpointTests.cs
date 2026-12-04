using System.Net.Http.Json;
using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Features.Accounts;
using Clovance.ApiService.Features.Accounts.CreateAccount;
using Microsoft.AspNetCore.Mvc;

namespace Clovance.IntegrationTests.Features.Accounts;

public class CreateAccountEndpointTests : AccountIntegrationTestBase
{
    public CreateAccountEndpointTests(AspireFixture fixture) : base(fixture)
    {
    }

    [Fact]
    public async Task CreateAccountEndpoint_ReturnsCreatedAccount()
    {
        AuthenticateAsRegularUser();

        var command = new CreateAccountCommand(
            Name: $"Checking-{Guid.CreateVersion7()}",
            Type: AccountType.Checking,
            Currency: "EUR",
            OpeningBalance: 100m,
            OpeningDate: new DateOnly(2025, 1, 10),
            OpeningDescription: "Opening balance");

        var response = await Client.PostAsJsonAsync("/api/accounts", command, TestContext.Current.CancellationToken);
        var account = await ReadJsonAsync<AccountDto>(response.Content);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(account);
        Assert.Equal(command.Name, account!.Name);
        Assert.Equal(command.Type, account.Type);
        Assert.Equal(command.Currency, account.Currency);
        Assert.False(account.IsDeleted);
    }

    [Fact]
    public async Task CreateAccountEndpoint_ReturnsBadRequest_ForInvalidRequest()
    {
        AuthenticateAsRegularUser();

        var response = await Client.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountCommand("", AccountType.Checking, "EUR", 100m, new DateOnly(2025, 1, 10), "Opening balance"),
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAccountEndpoint_ReturnsUnauthorized_ForUnauthenticatedUser()
    {
        AuthenticateWithToken(string.Empty);

        var response = await Client.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountCommand("Checking", AccountType.Checking, "EUR", 100m, new DateOnly(2025, 1, 10), "Opening balance"),
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(AccountType.Loan)]
    [InlineData(AccountType.Mortgage)]
    public async Task CreateAccountEndpoint_ReturnsBadRequest_ForPositiveDebtOpeningBalance(AccountType type)
    {
        AuthenticateAsRegularUser();
        var name = $"Positive-{Guid.CreateVersion7()}";

        var response = await Client.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountCommand(name, type, "EUR", 200m, new DateOnly(2025, 1, 10), "Opening balance"),
            TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "accounts.account.opening_balance.sign_invalid",
            problem?.Extensions["errorCode"]?.ToString());

        // The rejection must not leave a half-created account behind.
        var accountsResponse = await Client.GetAsync(
            "/api/accounts",
            TestContext.Current.CancellationToken);
        var accounts = await ReadJsonAsync<List<AccountDto>>(accountsResponse.Content);
        Assert.NotNull(accounts);
        Assert.DoesNotContain(accounts!, account => account.Name == name);
    }

    [Fact]
    public async Task CreateAccountEndpoint_AcceptsNegativeLoanOpeningBalance()
    {
        AuthenticateAsRegularUser();

        var account = await CreateAccountAsync(type: AccountType.Loan, openingBalance: -20000m);

        Assert.Equal(AccountType.Loan, account.Type);
    }

    [Fact]
    public async Task CreateAccountEndpoint_AcceptsPositiveCreditCardOpeningBalance()
    {
        AuthenticateAsRegularUser();

        var account = await CreateAccountAsync(type: AccountType.CreditCard, openingBalance: 150m);

        Assert.Equal(AccountType.CreditCard, account.Type);
    }
}
