using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Categories.GetCategories;
using Clovance.ApiService.Features.Categories.GetCategoryById;
using Clovance.ApiService.Shared;

namespace Clovance.UnitTests.Features.Categories;

public class CategoryQueryHandlerTests : CategoryHandlerTestBase
{
    [Fact]
    public async Task GetCategories_ExcludesArchivedByDefaultAndIncludesThemOnRequest()
    {
        var active = CreateCategory("Groceries");
        var archived = CreateCategory("Transport");
        archived.Archive(Guid.CreateVersion7(), hasActiveChildren: false);
        Context.Categories.AddRange(active, archived);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new GetCategoriesQueryHandler(Context);

        var activeResult = await handler.HandleAsync(
            new GetCategoriesQuery(Type: null),
            TestContext.Current.CancellationToken);

        Assert.True(activeResult.IsSuccess);
        Assert.Single(activeResult.Value.Categories);
        Assert.Equal("Groceries", activeResult.Value.Categories[0].Name);

        var allResult = await handler.HandleAsync(
            new GetCategoriesQuery(Type: null, IncludeArchived: true),
            TestContext.Current.CancellationToken);

        Assert.Equal(2, allResult.Value.Categories.Count);
    }

    [Fact]
    public async Task GetCategories_FiltersByType()
    {
        Context.Categories.AddRange(
            CreateCategory("Groceries", CategoryType.Expense),
            CreateCategory("Salary", CategoryType.Income));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new GetCategoriesQueryHandler(Context);

        var result = await handler.HandleAsync(
            new GetCategoriesQuery(CategoryType.Income),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var category = Assert.Single(result.Value.Categories);
        Assert.Equal("Salary", category.Name);
        Assert.Equal(CategoryType.Income, category.Type);
    }

    [Fact]
    public async Task GetCategories_ReturnsUsageCountAndParentName()
    {
        var parent = CreateCategory("Everyday");
        var child = CreateCategory("Groceries", parent: parent);
        Context.Categories.AddRange(parent, child);
        Context.Transactions.Add(CreateTransaction(-20m, TransactionType.Expense, child.Id.Value));
        Context.Transactions.Add(CreateTransaction(-30m, TransactionType.Expense, child.Id.Value));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new GetCategoriesQueryHandler(Context);

        var result = await handler.HandleAsync(
            new GetCategoriesQuery(Type: null),
            TestContext.Current.CancellationToken);

        var childDto = Assert.Single(result.Value.Categories, c => c.Name == "Groceries");
        Assert.Equal(2, childDto.UsageCount);
        Assert.Equal("Everyday", childDto.ParentName);
        Assert.Equal(parent.Id.Value, childDto.ParentId);
    }

    [Fact]
    public async Task GetCategoryById_WhenItExists_ReturnsItWithUsageCount()
    {
        var category = CreateCategory("Groceries");
        Context.Categories.Add(category);
        Context.Transactions.Add(CreateTransaction(-20m, TransactionType.Expense, category.Id.Value));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new GetCategoryByIdQueryHandler(Context);

        var result = await handler.HandleAsync(
            new GetCategoryByIdQuery(category.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Groceries", result.Value.Category.Name);
        Assert.Equal(1, result.Value.Category.UsageCount);
    }

    [Fact]
    public async Task GetCategoryById_WhenItDoesNotExist_ReturnsNotFound()
    {
        var handler = new GetCategoryByIdQueryHandler(Context);

        var result = await handler.HandleAsync(
            new GetCategoryByIdQuery(Guid.NewGuid()),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryNotFound, result.Error?.Code);
    }
}
