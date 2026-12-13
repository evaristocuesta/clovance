using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Categories.CreateCategory;
using Clovance.ApiService.Shared;
using Microsoft.EntityFrameworkCore;

namespace Clovance.UnitTests.Features.Categories;

public class CreateCategoryCommandHandlerTests : CategoryHandlerTestBase
{
    private readonly CreateCategoryCommandHandler _handler;

    public CreateCategoryCommandHandlerTests()
    {
        _handler = new CreateCategoryCommandHandler(Context, HttpContextAccessor);
    }

    [Fact]
    public async Task HandleAsync_WhenRootCategoryIsValid_CreatesIt()
    {
        var userId = Guid.CreateVersion7();
        Authenticate(userId);

        var result = await _handler.HandleAsync(
            new CreateCategoryCommand("Groceries", CategoryType.Expense, null, "#22C55E"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Groceries", result.Value.Category.Name);
        Assert.Equal(CategoryType.Expense, result.Value.Category.Type);
        Assert.Equal("#22C55E", result.Value.Category.Color);
        Assert.Equal(0, result.Value.Category.SortOrder);
        Assert.Null(result.Value.Category.ParentId);

        var stored = await Context.Categories.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(userId, stored.CreatedBy);
    }

    [Fact]
    public async Task HandleAsync_WhenParentIsValid_CreatesChildAfterItsSiblings()
    {
        var userId = Guid.CreateVersion7();
        Authenticate(userId);

        var parent = CreateCategory("Everyday");
        var firstChild = CreateCategory("Groceries", parent: parent, sortOrder: 3);
        Context.Categories.AddRange(parent, firstChild);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new CreateCategoryCommand("Transport", CategoryType.Expense, parent.Id.Value, null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(parent.Id.Value, result.Value.Category.ParentId);
        Assert.Equal("Everyday", result.Value.Category.ParentName);
        Assert.Equal(4, result.Value.Category.SortOrder);
    }

    [Fact]
    public async Task HandleAsync_WhenSiblingNameDiffersOnlyInCase_ReturnsDuplicate()
    {
        Authenticate(Guid.CreateVersion7());

        Context.Categories.Add(CreateCategory("Groceries"));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new CreateCategoryCommand("groceries", CategoryType.Expense, null, null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryNameDuplicate, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenParentDoesNotExist_ReturnsParentNotFound()
    {
        Authenticate(Guid.CreateVersion7());

        var result = await _handler.HandleAsync(
            new CreateCategoryCommand("Groceries", CategoryType.Expense, Guid.NewGuid(), null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryParentNotFound, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenParentHasAnotherType_ReturnsParentTypeMismatch()
    {
        Authenticate(Guid.CreateVersion7());

        var parent = CreateCategory("Salary", CategoryType.Income);
        Context.Categories.Add(parent);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new CreateCategoryCommand("Groceries", CategoryType.Expense, parent.Id.Value, null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryParentTypeMismatch, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenParentIsAChild_ReturnsMaxDepthExceeded()
    {
        Authenticate(Guid.CreateVersion7());

        var root = CreateCategory("Everyday");
        var child = CreateCategory("Groceries", parent: root);
        Context.Categories.AddRange(root, child);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new CreateCategoryCommand("Fruit", CategoryType.Expense, child.Id.Value, null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryMaxDepthExceeded, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
    {
        var result = await _handler.HandleAsync(
            new CreateCategoryCommand("Groceries", CategoryType.Expense, null, null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Auth.UserNotAuthenticated, result.Error?.Code);
    }
}
