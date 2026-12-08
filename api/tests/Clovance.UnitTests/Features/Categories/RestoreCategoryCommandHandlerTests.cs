using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Categories.RestoreCategory;
using Clovance.ApiService.Shared;
using Microsoft.EntityFrameworkCore;

namespace Clovance.UnitTests.Features.Categories;

public class RestoreCategoryCommandHandlerTests : CategoryHandlerTestBase
{
    private readonly RestoreCategoryCommandHandler _handler;

    public RestoreCategoryCommandHandlerTests()
    {
        _handler = new RestoreCategoryCommandHandler(Context, HttpContextAccessor);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryIsArchived_RestoresIt()
    {
        var userId = Guid.CreateVersion7();
        Authenticate(userId);

        var category = CreateCategory("Groceries");
        category.Archive(Guid.CreateVersion7(), hasActiveChildren: false);
        Context.Categories.Add(category);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new RestoreCategoryCommand(category.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.False(category.IsDeleted);
        Assert.Null(category.DeletedAt);
        Assert.Equal(userId, category.ModifiedBy);
    }

    [Fact]
    public async Task HandleAsync_WhenParentIsStillArchived_ReturnsParentArchived()
    {
        Authenticate(Guid.CreateVersion7());

        var parent = CreateCategory("Everyday");
        var child = CreateCategory("Groceries", parent: parent);
        child.Archive(Guid.CreateVersion7(), hasActiveChildren: false);
        parent.Archive(Guid.CreateVersion7(), hasActiveChildren: false);
        Context.Categories.AddRange(parent, child);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new RestoreCategoryCommand(child.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryParentArchived, result.Error?.Code);
        Assert.True(child.IsDeleted);
    }

    [Fact]
    public async Task HandleAsync_WhenCategoryDoesNotExist_ReturnsNotFound()
    {
        Authenticate(Guid.CreateVersion7());

        var result = await _handler.HandleAsync(
            new RestoreCategoryCommand(Guid.NewGuid()),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryNotFound, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
    {
        var category = CreateCategory("Groceries");
        category.Archive(Guid.CreateVersion7(), hasActiveChildren: false);
        Context.Categories.Add(category);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new RestoreCategoryCommand(category.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Auth.UserNotAuthenticated, result.Error?.Code);
    }
}
