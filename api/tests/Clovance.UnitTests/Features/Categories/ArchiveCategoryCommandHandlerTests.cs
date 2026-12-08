using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Categories.ArchiveCategory;
using Clovance.ApiService.Shared;
using Microsoft.EntityFrameworkCore;

namespace Clovance.UnitTests.Features.Categories;

public class ArchiveCategoryCommandHandlerTests : CategoryHandlerTestBase
{
    private readonly ArchiveCategoryCommandHandler _handler;

    public ArchiveCategoryCommandHandlerTests()
    {
        _handler = new ArchiveCategoryCommandHandler(Context, HttpContextAccessor);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryIsAUsedLeaf_ArchivesIt()
    {
        var userId = Guid.CreateVersion7();
        Authenticate(userId);

        var category = CreateCategory("Groceries");
        Context.Categories.Add(category);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new ArchiveCategoryCommand(category.Id.Value, ReassignTo: null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.True(category.IsDeleted);
        Assert.Equal(userId, category.DeletedBy);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryHasActiveChildren_ReturnsHasChildren()
    {
        Authenticate(Guid.CreateVersion7());

        var parent = CreateCategory("Everyday");
        var child = CreateCategory("Groceries", parent: parent);
        Context.Categories.AddRange(parent, child);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new ArchiveCategoryCommand(parent.Id.Value, ReassignTo: null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryHasChildren, result.Error?.Code);
        Assert.False(parent.IsDeleted);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryIsInUseWithoutReassignment_ReturnsInUse()
    {
        Authenticate(Guid.CreateVersion7());

        var category = CreateCategory("Groceries");
        Context.Categories.Add(category);
        Context.Transactions.Add(CreateTransaction(-20m, TransactionType.Expense, category.Id.Value));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new ArchiveCategoryCommand(category.Id.Value, ReassignTo: null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryInUse, result.Error?.Code);
        Assert.False(category.IsDeleted);
    }

    [Fact]
    public async Task HandleAsync_WhenInUseAndReassignmentIsValid_MovesTransactionsAndArchives()
    {
        Authenticate(Guid.CreateVersion7());

        var category = CreateCategory("Groceries");
        var target = CreateCategory("Food");
        Context.Categories.AddRange(category, target);
        Context.Transactions.Add(CreateTransaction(-20m, TransactionType.Expense, category.Id.Value));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new ArchiveCategoryCommand(category.Id.Value, ReassignTo: target.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.True(category.IsDeleted);

        var transaction = await Context.Transactions.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(target.Id, transaction.CategoryId);
    }

    [Fact]
    public async Task HandleAsync_WhenReassignmentTargetHasAnotherType_ReturnsTypeMismatch()
    {
        Authenticate(Guid.CreateVersion7());

        var category = CreateCategory("Groceries");
        var incomeTarget = CreateCategory("Salary", CategoryType.Income);
        Context.Categories.AddRange(category, incomeTarget);
        Context.Transactions.Add(CreateTransaction(-20m, TransactionType.Expense, category.Id.Value));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new ArchiveCategoryCommand(category.Id.Value, ReassignTo: incomeTarget.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryTypeMismatch, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryDoesNotExist_ReturnsNotFound()
    {
        Authenticate(Guid.CreateVersion7());

        var result = await _handler.HandleAsync(
            new ArchiveCategoryCommand(Guid.NewGuid(), ReassignTo: null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryNotFound, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
    {
        var category = CreateCategory("Groceries");
        Context.Categories.Add(category);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new ArchiveCategoryCommand(category.Id.Value, ReassignTo: null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Auth.UserNotAuthenticated, result.Error?.Code);
    }
}
