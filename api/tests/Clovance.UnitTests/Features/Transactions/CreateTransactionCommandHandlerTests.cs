using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Transactions.CreateTransaction;
using Clovance.ApiService.Shared;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace Clovance.UnitTests.Features.Transactions;

public class CreateTransactionCommandHandlerTests : TransactionHandlerTestBase
{
    private readonly CreateTransactionCommandHandler _handler;

    public CreateTransactionCommandHandlerTests()
    {
        _handler = new CreateTransactionCommandHandler(Context, HttpContextAccessor);
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsAuthenticatedAndAccountExists_CreatesTransaction()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        await Context.Accounts.AddAsync(account, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Authenticate(userId);

        var command = new CreateTransactionCommand(
            new DateOnly(2025, 1, 15),
            "Salary",
            1250m,
            TransactionType.Income,
            account.Id.Value);

        var result = await _handler.HandleAsync(command, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1250m, result.Value.Transaction.Amount);
        Assert.Equal(TransactionType.Income, result.Value.Transaction.Type);
        Assert.Equal("Salary", result.Value.Transaction.Description);

        var transaction = await Context.Transactions
            .SingleAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1250m, transaction.Amount.Value);
        Assert.Equal(TransactionType.Income, transaction.Type);
        Assert.Equal(account.Id.Value, transaction.AccountId.Value);
    }

    [Fact]
    public async Task HandleAsync_WhenAccountNotFound_ReturnsAccountNotFoundError()
    {
        var userId = Guid.CreateVersion7();
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new CreateTransactionCommand(new DateOnly(2025, 1, 15), "Salary", 1250m, TransactionType.Income, Guid.NewGuid()),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Accounts.AccountNotFound, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryMatchesType_AssignsIt()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var category = CreateCategory("Salary", CategoryType.Income, userId);
        Context.Accounts.Add(account);
        Context.Categories.Add(category);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new CreateTransactionCommand(
                new DateOnly(2025, 1, 15),
                "Salary",
                1250m,
                TransactionType.Income,
                account.Id.Value,
                category.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(category.Id.Value, result.Value.Transaction.CategoryId);
        Assert.Equal("Salary", result.Value.Transaction.CategoryName);

        var transaction = await Context.Transactions.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(category.Id, transaction.CategoryId);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryHasAnotherType_ReturnsTypeMismatch()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var category = CreateCategory("Groceries", CategoryType.Expense, userId);
        Context.Accounts.Add(account);
        Context.Categories.Add(category);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new CreateTransactionCommand(
                new DateOnly(2025, 1, 15),
                "Salary",
                1250m,
                TransactionType.Income,
                account.Id.Value,
                category.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryTypeMismatch, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryIsArchived_ReturnsArchived()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        var category = CreateCategory("Salary", CategoryType.Income, userId);
        category.Archive(userId, hasActiveChildren: false);
        Context.Accounts.Add(account);
        Context.Categories.Add(category);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new CreateTransactionCommand(
                new DateOnly(2025, 1, 15),
                "Salary",
                1250m,
                TransactionType.Income,
                account.Id.Value,
                category.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryArchived, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryDoesNotExist_ReturnsNotFound()
    {
        var userId = Guid.CreateVersion7();
        var account = CreateAccount("Checking", AccountType.Checking, "EUR", userId);
        Context.Accounts.Add(account);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new CreateTransactionCommand(
                new DateOnly(2025, 1, 15),
                "Salary",
                1250m,
                TransactionType.Income,
                account.Id.Value,
                Guid.NewGuid()),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryNotFound, result.Error?.Code);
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
