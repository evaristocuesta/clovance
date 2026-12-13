using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Transactions;
using Clovance.ApiService.Features.Transactions.UpdateTransaction;
using Clovance.ApiService.Shared;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace Clovance.UnitTests.Features.Transactions;

public class UpdateTransactionCommandHandlerTests : TransactionHandlerTestBase
{
    private readonly UpdateTransactionCommandHandler _handler;

    public UpdateTransactionCommandHandlerTests()
    {
        _handler = new UpdateTransactionCommandHandler(Context, HttpContextAccessor);
    }

    [Fact]
    public async Task HandleAsync_WhenTransactionExistsAndUserIsAuthenticated_UpdatesTransaction()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);

        await Context.Accounts.AddAsync(account, TestContext.Current.CancellationToken);

        var transaction = Transaction.Create(100m, TransactionType.Income, "Initial salary", account.Id.Value, new DateOnly(2025, 5, 1), userId);
        await Context.Transactions.AddAsync(transaction, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Authenticate(userId);

        var command = new UpdateTransactionCommand(
            transaction.ToDto(account.Name.Value, account.Currency.Code) with
            {
                Date = new DateOnly(2025, 5, 10),
                Description = "Updated salary",
                Amount = 250m,
                Type = TransactionType.Income,
                AccountId = account.Id.Value,
                AccountName = account.Name.Value,
                Currency = account.Currency.Code
            });

        var result = await _handler.HandleAsync(command, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(250m, result.Value.Transaction.Amount);
        Assert.Equal("Updated salary", result.Value.Transaction.Description);

        var updated = await Context.Transactions
            .SingleAsync(t => t.Id == transaction.Id, TestContext.Current.CancellationToken);

        Assert.Equal(250m, updated.Amount.Value);
        Assert.Equal("Updated salary", updated.Description.Value);
    }

    [Fact]
    public async Task HandleAsync_WhenTransactionNotFound_ReturnsTransactionNotFoundError()
    {
        var userId = Guid.CreateVersion7();
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(new TransactionDto(Guid.NewGuid(), new DateOnly(2025, 6, 1), "Salary", 100m, null, TransactionType.Income, Guid.NewGuid(), "Checking", "EUR", null, null, null, null, null, null, 0)),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Transactions.TransactionNotFound, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenAccountDoesNotExist_ReturnsAccountNotFoundError()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        await Context.Accounts.AddAsync(account, TestContext.Current.CancellationToken);

        var transaction = Transaction.Create(100m, TransactionType.Income, "Initial salary", account.Id.Value, new DateOnly(2025, 5, 1), userId);
        await Context.Transactions.AddAsync(transaction, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(transaction.ToDto(account.Name.Value, account.Currency.Code) with { AccountId = Guid.NewGuid() }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Accounts.AccountNotFound, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenAccountCannotAcceptThisTransactionType_ReturnsInvalidAccountError()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Mortgage", AccountType.Mortgage, "EUR", userId);
        await Context.Accounts.AddAsync(account, TestContext.Current.CancellationToken);

        var transaction = Transaction.Create(100m, TransactionType.Income, "Initial salary", account.Id.Value, new DateOnly(2025, 5, 1), userId);
        await Context.Transactions.AddAsync(transaction, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(transaction.ToDto(account.Name.Value, account.Currency.Code) with { Type = TransactionType.Income }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Accounts.AccountTypeInvalid, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsNotAuthenticated_ReturnsUnauthorizedError()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        await Context.Accounts.AddAsync(account, TestContext.Current.CancellationToken);

        var transaction = Transaction.Create(100m, TransactionType.Income, "Initial salary", account.Id.Value, new DateOnly(2025, 5, 1), userId);
        await Context.Transactions.AddAsync(transaction, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        HttpContextAccessor.HttpContext.Returns(new Microsoft.AspNetCore.Http.DefaultHttpContext());

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(transaction.ToDto(account.Name.Value, account.Currency.Code) with { Amount = 200m, Description = "Updated salary" }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Auth.UserNotAuthenticated, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenStoredTransactionIsTransfer_ReturnsTypeInvalidAndLeavesPairUntouched()
    {
        var userId = Guid.CreateVersion7();
        var from = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var to = CreateAccount("Savings", AccountType.Savings, "EUR", userId);
        await Context.Accounts.AddRangeAsync(from, to);

        var pair = CreateTransferPair(from.Id.Value, to.Id.Value, amount: 200m, createdBy: userId);
        await Context.Transactions.AddRangeAsync(pair.From, pair.To);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(pair.From.ToDto(from.Name.Value, from.Currency.Code) with
            {
                Type = TransactionType.Expense,
                Description = "Converted"
            }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Transactions.TypeInvalid, result.Error?.Code);

        var storedFrom = await Context.Transactions.SingleAsync(t => t.Id == pair.From.Id, TestContext.Current.CancellationToken);
        var storedTo = await Context.Transactions.SingleAsync(t => t.Id == pair.To.Id, TestContext.Current.CancellationToken);
        Assert.Equal(TransactionType.Transfer, storedFrom.Type);
        Assert.Equal(-200m, storedFrom.Amount.Value);
        Assert.Equal("Transfer", storedFrom.Description.Value);
        Assert.Equal(TransactionType.Transfer, storedTo.Type);
        Assert.Equal(200m, storedTo.Amount.Value);
    }

    [Fact]
    public async Task HandleAsync_WhenStoredTransactionIsLoanPayment_ReturnsTypeInvalidAndLeavesPairUntouched()
    {
        var userId = Guid.CreateVersion7();
        var from = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var to = CreateAccount("Mortgage", AccountType.Mortgage, "EUR", userId);
        await Context.Accounts.AddRangeAsync(from, to);

        var pair = CreateLoanPaymentPair(from.Id.Value, to.Id.Value, createdBy: userId);
        await Context.Transactions.AddRangeAsync(pair.From, pair.To);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(pair.From.ToDto(from.Name.Value, from.Currency.Code) with
            {
                Type = TransactionType.Expense
            }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Transactions.TypeInvalid, result.Error?.Code);

        var storedTo = await Context.Transactions.SingleAsync(t => t.Id == pair.To.Id, TestContext.Current.CancellationToken);
        Assert.Equal(TransactionType.LoanPayment, storedTo.Type);
        Assert.Equal(pair.To.Amount.Value, storedTo.Amount.Value);
    }

    [Theory]
    [InlineData(TransactionType.Transfer)]
    [InlineData(TransactionType.LoanPayment)]
    public async Task HandleAsync_WhenRequestingAPairType_ReturnsTypeInvalid(TransactionType requestedType)
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        await Context.Accounts.AddAsync(account, TestContext.Current.CancellationToken);

        var transaction = Transaction.Create(100m, TransactionType.Income, "Salary", account.Id.Value, new DateOnly(2025, 5, 1), userId);
        await Context.Transactions.AddAsync(transaction, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(transaction.ToDto(account.Name.Value, account.Currency.Code) with
            {
                Type = requestedType
            }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Transactions.TypeInvalid, result.Error?.Code);

        var stored = await Context.Transactions.SingleAsync(t => t.Id == transaction.Id, TestContext.Current.CancellationToken);
        Assert.Equal(TransactionType.Income, stored.Type);
        Assert.Equal(100m, stored.Amount.Value);
    }

    [Theory]
    [InlineData(TransactionType.Expense, TransactionType.OpeningBalance)]
    [InlineData(TransactionType.OpeningBalance, TransactionType.Expense)]
    public async Task HandleAsync_WhenTransitioningToOrFromOpeningBalance_ReturnsTransitionNotAllowed(
        TransactionType storedType,
        TransactionType requestedType)
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        await Context.Accounts.AddAsync(account, TestContext.Current.CancellationToken);

        var amount = storedType == TransactionType.Expense ? -50m : 50m;
        var transaction = Transaction.Create(amount, storedType, "Original", account.Id.Value, new DateOnly(2025, 5, 1), userId);
        await Context.Transactions.AddAsync(transaction, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(transaction.ToDto(account.Name.Value, account.Currency.Code) with
            {
                Type = requestedType,
                Description = "Converted"
            }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Transactions.TypeTransitionNotAllowed, result.Error?.Code);

        var stored = await Context.Transactions.SingleAsync(t => t.Id == transaction.Id, TestContext.Current.CancellationToken);
        Assert.Equal(storedType, stored.Type);
        Assert.Equal(amount, stored.Amount.Value);
        Assert.Equal("Original", stored.Description.Value);
    }

    [Fact]
    public async Task HandleAsync_WhenEditingAnOpeningBalance_UsesTheGenericEndpoint()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        await Context.Accounts.AddAsync(account, TestContext.Current.CancellationToken);

        var transaction = Transaction.CreateOpeningBalance(500m, "Opening balance", account.Id.Value, new DateOnly(2025, 1, 1), userId);
        await Context.Transactions.AddAsync(transaction, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(transaction.ToDto(account.Name.Value, account.Currency.Code) with
            {
                Amount = 450m,
                Description = "Corrected opening balance"
            }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);

        var stored = await Context.Transactions.SingleAsync(t => t.Id == transaction.Id, TestContext.Current.CancellationToken);
        Assert.Equal(TransactionType.OpeningBalance, stored.Type);
        Assert.Equal(450m, stored.Amount.Value);
        Assert.Equal("Corrected opening balance", stored.Description.Value);
    }

    [Fact]
    public async Task HandleAsync_WhenFlippingIncomeToExpense_NegatesTheAmount()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        await Context.Accounts.AddAsync(account, TestContext.Current.CancellationToken);

        var transaction = Transaction.Create(100m, TransactionType.Income, "Wrongly typed", account.Id.Value, new DateOnly(2025, 5, 1), userId);
        await Context.Transactions.AddAsync(transaction, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(transaction.ToDto(account.Name.Value, account.Currency.Code) with
            {
                Type = TransactionType.Expense,
                Amount = -100m
            }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);

        var stored = await Context.Transactions.SingleAsync(t => t.Id == transaction.Id, TestContext.Current.CancellationToken);
        Assert.Equal(TransactionType.Expense, stored.Type);
        Assert.Equal(-100m, stored.Amount.Value);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryMatchesType_AssignsIt()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var category = CreateCategory("Salary", CategoryType.Income, userId);
        Context.Accounts.Add(account);
        Context.Categories.Add(category);

        var transaction = Transaction.Create(100m, TransactionType.Income, "Initial salary", account.Id.Value, new DateOnly(2025, 5, 1), userId);
        Context.Transactions.Add(transaction);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(transaction.ToDto(account.Name.Value, account.Currency.Code) with
            {
                CategoryId = category.Id.Value
            }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Salary", result.Value.Transaction.CategoryName);

        var stored = await Context.Transactions.SingleAsync(t => t.Id == transaction.Id, TestContext.Current.CancellationToken);
        Assert.Equal(category.Id, stored.CategoryId);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryHasAnotherType_ReturnsTypeMismatch()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var category = CreateCategory("Groceries", CategoryType.Expense, userId);
        Context.Accounts.Add(account);
        Context.Categories.Add(category);

        var transaction = Transaction.Create(100m, TransactionType.Income, "Initial salary", account.Id.Value, new DateOnly(2025, 5, 1), userId);
        Context.Transactions.Add(transaction);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(transaction.ToDto(account.Name.Value, account.Currency.Code) with
            {
                CategoryId = category.Id.Value
            }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryTypeMismatch, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenClearingTheCategory_RemovesIt()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var category = CreateCategory("Salary", CategoryType.Income, userId);
        Context.Accounts.Add(account);
        Context.Categories.Add(category);

        var transaction = Transaction.Create(100m, TransactionType.Income, "Initial salary", account.Id.Value, new DateOnly(2025, 5, 1), userId);
        transaction.ChangeCategory(category.Id, userId);
        Context.Transactions.Add(transaction);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(transaction.ToDto(account.Name.Value, account.Currency.Code) with
            {
                CategoryId = null
            }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);

        var stored = await Context.Transactions.SingleAsync(t => t.Id == transaction.Id, TestContext.Current.CancellationToken);
        Assert.Null(stored.CategoryId);
    }

    [Fact]
    public async Task HandleAsync_WhenOpeningBalanceHasACategory_ReturnsNotAllowed()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var category = CreateCategory("Salary", CategoryType.Income, userId);
        Context.Accounts.Add(account);
        Context.Categories.Add(category);

        var transaction = Transaction.CreateOpeningBalance(100m, "Opening balance", account.Id.Value, new DateOnly(2025, 5, 1), userId);
        Context.Transactions.Add(transaction);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new UpdateTransactionCommand(transaction.ToDto(account.Name.Value, account.Currency.Code) with
            {
                CategoryId = category.Id.Value
            }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryNotAllowedForType, result.Error?.Code);
    }

    private static Category CreateCategory(string name, CategoryType type, Guid createdBy)
    {
        return Category.Create(
            CategoryName.Create(name),
            type,
            parent: null,
            color: null,
            sortOrder: 0,
            createdBy);
    }
}
