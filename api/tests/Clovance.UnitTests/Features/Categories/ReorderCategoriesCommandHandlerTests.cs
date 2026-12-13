using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Categories.ReorderCategories;
using Clovance.ApiService.Shared;
using Microsoft.EntityFrameworkCore;

namespace Clovance.UnitTests.Features.Categories;

public class ReorderCategoriesCommandHandlerTests : CategoryHandlerTestBase
{
    private readonly ReorderCategoriesCommandHandler _handler;

    public ReorderCategoriesCommandHandlerTests()
    {
        _handler = new ReorderCategoriesCommandHandler(Context, HttpContextAccessor);
    }

    [Fact]
    public async Task HandleAsync_WhenAllCategoriesExist_UpdatesSortOrders()
    {
        var userId = Guid.CreateVersion7();
        Authenticate(userId);

        var first = CreateCategory("Groceries", sortOrder: 0);
        var second = CreateCategory("Transport", sortOrder: 1);
        Context.Categories.AddRange(first, second);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _handler.HandleAsync(
            new ReorderCategoriesCommand(
            [
                new CategoryOrderItem(first.Id.Value, 5),
                new CategoryOrderItem(second.Id.Value, 2)
            ]),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, first.SortOrder);
        Assert.Equal(2, second.SortOrder);
        Assert.Equal(userId, first.ModifiedBy);
    }

    [Fact]
    public async Task HandleAsync_WhenACategoryDoesNotExist_ReturnsNotFound()
    {
        Authenticate(Guid.CreateVersion7());

        var result = await _handler.HandleAsync(
            new ReorderCategoriesCommand([new CategoryOrderItem(Guid.NewGuid(), 1)]),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryNotFound, result.Error?.Code);
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
    {
        var result = await _handler.HandleAsync(
            new ReorderCategoriesCommand([new CategoryOrderItem(Guid.CreateVersion7(), 1)]),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Auth.UserNotAuthenticated, result.Error?.Code);
    }
}
