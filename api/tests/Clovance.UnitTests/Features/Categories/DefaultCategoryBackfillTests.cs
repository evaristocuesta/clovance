using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Categories;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.UnitTests.Features.Categories;

public class DefaultCategoryBackfillTests
{
    [Fact]
    public async Task SeedAsync_WhenThereAreNoUsers_DoesNothing()
    {
        await using var context = TestDbContextFactory.CreateInMemoryDbContext();

        await DefaultCategoryBackfill.SeedAsync(
            context,
            "es",
            TestContext.Current.CancellationToken);

        Assert.Empty(await context.Categories.ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SeedAsync_WhenAnExistingInstallationHasUsers_SeedsTheTreeWithARealCreator()
    {
        await using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var user = await AddUserAsync(context);

        await DefaultCategoryBackfill.SeedAsync(
            context,
            "es",
            TestContext.Current.CancellationToken);

        var categories = await context.Categories.ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(26, categories.Count);
        Assert.All(categories, category => Assert.Equal(user.Id, category.CreatedBy));
        Assert.Contains(
            categories,
            category => category.Type == CategoryType.Income && category.Name.Value == "Salario");
        Assert.Contains(
            categories,
            category => category.Type == CategoryType.Expense && category.Name.Value == "Supermercado");
    }

    [Fact]
    public async Task SeedAsync_SeedsAnEnglishTreeWhenTheDefaultLanguageIsEnglish()
    {
        await using var context = TestDbContextFactory.CreateInMemoryDbContext();
        await AddUserAsync(context);

        await DefaultCategoryBackfill.SeedAsync(
            context,
            "en",
            TestContext.Current.CancellationToken);

        var categories = await context.Categories.ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(26, categories.Count);
        Assert.Contains(
            categories,
            category => category.Type == CategoryType.Income && category.Name.Value == "Salary");
    }

    [Fact]
    public async Task SeedAsync_WhenTheInstallationAlreadyHasCategories_DoesNothing()
    {
        await using var context = TestDbContextFactory.CreateInMemoryDbContext();
        await AddUserAsync(context);
        context.Categories.Add(
            Category.Create(
                CategoryName.Create("Existing"),
                CategoryType.Expense,
                parent: null,
                color: null,
                sortOrder: 0,
                createdBy: Guid.CreateVersion7()));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        await DefaultCategoryBackfill.SeedAsync(
            context,
            "es",
            TestContext.Current.CancellationToken);

        Assert.Equal(
            1,
            await context.Categories.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SeedAsync_WhenEveryCategoryIsArchived_DoesNotReSeed()
    {
        await using var context = TestDbContextFactory.CreateInMemoryDbContext();
        await AddUserAsync(context);

        var category = Category.Create(
            CategoryName.Create("Archived"),
            CategoryType.Expense,
            parent: null,
            color: null,
            sortOrder: 0,
            createdBy: Guid.CreateVersion7());
        category.Archive(Guid.CreateVersion7(), hasActiveChildren: false);
        context.Categories.Add(category);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        await DefaultCategoryBackfill.SeedAsync(
            context,
            "es",
            TestContext.Current.CancellationToken);

        Assert.Equal(
            1,
            await context.Categories.CountAsync(TestContext.Current.CancellationToken));
    }


    private static async Task<ApplicationUser> AddUserAsync(ClovanceDbContext context)
    {
        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            UserName = "admin@example.com",
            Email = "admin@example.com"
        };

        context.Users.Add(user);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return user;
    }
}
