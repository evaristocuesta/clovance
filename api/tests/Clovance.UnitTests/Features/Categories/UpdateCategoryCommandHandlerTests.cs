using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Categories.UpdateCategory;
using Clovance.ApiService.Shared;
using Microsoft.EntityFrameworkCore;

namespace Clovance.UnitTests.Features.Categories;

public class UpdateCategoryCommandHandlerTests : CategoryHandlerTestBase
{
    private readonly UpdateCategoryCommandHandler _handler;

    public UpdateCategoryCommandHandlerTests()
    {
        _handler = new UpdateCategoryCommandHandler(Context, HttpContextAccessor);
    }

    [Fact]
    public async Task HandleAsync_WhenValid_UpdatesTheCategory()
    {
        var userId = Guid.CreateVersion7();
        Authenticate(userId);

        var category = CreateCategory("Groceries");
        Context.Categories.Add(category);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Context.Entry(category).Property(x => x.Xmin).CurrentValue = 3u;
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new UpdateCategoryCommand(category.Id.Value, "Food", null, "#22C55E", 3u),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Food", result.Value.Category.Name);
        Assert.Equal("#22C55E", result.Value.Category.Color);
        Assert.Equal(userId, category.ModifiedBy);
    }

    [Fact]
    public async Task HandleAsync_WhenVersionIsStale_ReturnsStaleData()
    {
        Authenticate(Guid.CreateVersion7());

        var category = CreateCategory("Groceries");
        Context.Categories.Add(category);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Context.Entry(category).Property(x => x.Xmin).CurrentValue = 5u;
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new UpdateCategoryCommand(category.Id.Value, "Food", null, null, 4u),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Common.StaleData, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenSiblingHasTheSameName_ReturnsDuplicate()
    {
        Authenticate(Guid.CreateVersion7());

        var category = CreateCategory("Groceries");
        var sibling = CreateCategory("Transport");
        Context.Categories.AddRange(category, sibling);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new UpdateCategoryCommand(category.Id.Value, "transport", null, null, 0u),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryNameDuplicate, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenRenamingOnlyTheCaseOfItself_AllowsIt()
    {
        Authenticate(Guid.CreateVersion7());

        var category = CreateCategory("Groceries");
        Context.Categories.Add(category);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new UpdateCategoryCommand(category.Id.Value, "GROCERIES", null, null, 0u),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("GROCERIES", result.Value.Category.Name);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryIsArchived_ReturnsArchived()
    {
        Authenticate(Guid.CreateVersion7());

        var category = CreateCategory("Groceries");
        category.Archive(Guid.CreateVersion7(), hasActiveChildren: false);
        Context.Categories.Add(category);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new UpdateCategoryCommand(category.Id.Value, "Food", null, null, 0u),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryArchived, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenParentHasActiveChildren_ReturnsMaxDepthExceeded()
    {
        Authenticate(Guid.CreateVersion7());

        var parent = CreateCategory("Everyday");
        var child = CreateCategory("Groceries", parent: parent);
        var newParent = CreateCategory("Home");
        Context.Categories.AddRange(parent, child, newParent);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new UpdateCategoryCommand(parent.Id.Value, "Everyday", newParent.Id.Value, null, 0u),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryMaxDepthExceeded, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryDoesNotExist_ReturnsNotFound()
    {
        Authenticate(Guid.CreateVersion7());

        var result = await _handler.HandleAsync(
            new UpdateCategoryCommand(Guid.NewGuid(), "Food", null, null, 0u),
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
            new UpdateCategoryCommand(category.Id.Value, "Food", null, null, 0u),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Auth.UserNotAuthenticated, result.Error?.Code);
    }
}
