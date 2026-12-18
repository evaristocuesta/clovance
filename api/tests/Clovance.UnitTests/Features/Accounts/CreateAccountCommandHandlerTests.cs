using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Accounts.CreateAccount;
using Clovance.ApiService.Shared;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace Clovance.UnitTests.Features.Accounts;

public class CreateAccountCommandHandlerTests : AccountHandlerTestBase
{
    private readonly CreateAccountCommandHandler _handler;

    public CreateAccountCommandHandlerTests()
    {
        _handler = new CreateAccountCommandHandler(Context, HttpContextAccessor);
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsAuthenticated_CreatesAccountAndOpeningTransaction()
    {
        var userId = Guid.CreateVersion7();
        Authenticate(userId);

        var openingDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var command = new CreateAccountCommand(
            "Main account",
            AccountType.Checking,
            "USD",
            1250.50m,
            openingDate,
            "Opening Balance");

        var result = await _handler.HandleAsync(command, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Main account", result.Value.Account.Name);
        Assert.Equal(AccountType.Checking, result.Value.Account.Type);
        Assert.Equal("USD", result.Value.Account.Currency);

        var account = await Context.Accounts.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal("Main account", account.Name.Value);
        Assert.Equal(userId, account.CreatedBy);

        var transaction = await Context.Transactions.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(TransactionType.OpeningBalance, transaction.Type);
        Assert.Equal(1250.50m, transaction.Amount.Value);
        Assert.Equal("Opening Balance", transaction.Description.Value);
        Assert.Equal(account.Id.Value, transaction.AccountId.Value);
        Assert.Equal(openingDate, transaction.Date.Value);
    }

    [Fact]
    public async Task HandleAsync_WhenOpeningDateIsInTheFuture_ReturnsZeroBalance()
    {
        var userId = Guid.CreateVersion7();
        Authenticate(userId);

        var futureOpeningDate = DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(2);
        var command = new CreateAccountCommand(
            "Future account",
            AccountType.Checking,
            "EUR",
            1500m,
            futureOpeningDate,
            "Opening Balance");

        var result = await _handler.HandleAsync(command, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(0m, result.Value.Account.Balance);

        var transaction = await Context.Transactions.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(futureOpeningDate, transaction.Date.Value);
        Assert.Equal(1500m, transaction.Amount.Value);
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsNotAuthenticated_ReturnsUnauthorizedError()
    {
        HttpContextAccessor.HttpContext.Returns(new DefaultHttpContext());

        var result = await _handler.HandleAsync(new CreateAccountCommand(
            "Main account",
            AccountType.Checking,
            "USD",
            1000m,
            DateOnly.FromDateTime(DateTime.UtcNow),
            "Opening Balance"), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Auth.UserNotAuthenticated, result.Error?.Code);
    }

    [Theory]
    [InlineData(AccountType.Loan)]
    [InlineData(AccountType.Mortgage)]
    public async Task HandleAsync_WhenDebtOpeningBalanceIsPositive_ReturnsFailureAndPersistsNothing(AccountType type)
    {
        Authenticate(Guid.CreateVersion7());

        var result = await _handler.HandleAsync(new CreateAccountCommand(
            "Positive debt",
            type,
            "EUR",
            200m,
            DateOnly.FromDateTime(DateTime.UtcNow),
            "Opening Balance"), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Accounts.AccountOpeningBalanceSignInvalid, result.Error?.Code);
        Assert.Empty(Context.Accounts);
        Assert.Empty(Context.Transactions);
    }

    [Fact]
    public async Task HandleAsync_WhenLoanOpeningBalanceIsNegative_CreatesAccountAndOpeningTransaction()
    {
        var userId = Guid.CreateVersion7();
        Authenticate(userId);

        var result = await _handler.HandleAsync(new CreateAccountCommand(
            "Car loan",
            AccountType.Loan,
            "EUR",
            -20000m,
            DateOnly.FromDateTime(DateTime.UtcNow),
            "Opening Balance"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);

        var transaction = await Context.Transactions.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(TransactionType.OpeningBalance, transaction.Type);
        Assert.Equal(-20000m, transaction.Amount.Value);
    }

    [Fact]
    public async Task HandleAsync_WhenCreditCardOpeningBalanceIsPositive_CreatesAccount()
    {
        Authenticate(Guid.CreateVersion7());

        var result = await _handler.HandleAsync(new CreateAccountCommand(
            "Card with credit",
            AccountType.CreditCard,
            "EUR",
            150m,
            DateOnly.FromDateTime(DateTime.UtcNow),
            "Opening Balance"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Single(Context.Accounts);
    }

    }
