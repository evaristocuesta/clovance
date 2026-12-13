using Clovance.ApiService.Domain.Categories;

namespace Clovance.UnitTests.Domain.Categories;

public class CategoryTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();

    [Fact]
    public void Create_WhenCategoryIsRoot_LeavesParentEmpty()
    {
        var category = CreateCategory("Groceries");

        Assert.Null(category.ParentId);
        Assert.Equal(CategoryType.Expense, category.Type);
        Assert.Equal(UserId, category.CreatedBy);
        Assert.False(category.IsDeleted);
    }

    [Fact]
    public void Create_WhenParentIsRoot_AssignsParentId()
    {
        var parent = CreateCategory("Everyday");
        var child = CreateCategory("Groceries", parent: parent);

        Assert.Equal(parent.Id, child.ParentId);
    }

    [Fact]
    public void Create_WhenParentHasDifferentType_Throws()
    {
        var incomeParent = CreateCategory("Salary", CategoryType.Income);

        var exception = Assert.Throws<InvalidOperationException>(
            () => CreateCategory("Groceries", CategoryType.Expense, incomeParent));

        Assert.Contains("same type", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Create_WhenParentIsAlreadyAChild_Throws()
    {
        var root = CreateCategory("Everyday");
        var child = CreateCategory("Groceries", parent: root);

        var exception = Assert.Throws<InvalidOperationException>(
            () => CreateCategory("Fruit", parent: child));

        Assert.Contains("one level deep", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Update_WhenParentIsItself_Throws()
    {
        var category = CreateCategory("Groceries");

        var exception = Assert.Throws<InvalidOperationException>(
            () => category.Update(CategoryName.Create("Groceries"), category, null, UserId));

        Assert.Contains("own parent", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Update_ChangesNameColorAndParent()
    {
        var parent = CreateCategory("Everyday");
        var category = CreateCategory("Groceries");

        category.Update(
            CategoryName.Create("Food"),
            parent,
            CategoryColor.Create("#22C55E"),
            UserId);

        Assert.Equal("Food", category.Name.Value);
        Assert.Equal(parent.Id, category.ParentId);
        Assert.Equal("#22C55E", category.Color?.Value);
        Assert.Equal(UserId, category.ModifiedBy);
    }

    [Fact]
    public void ChangeSortOrder_UpdatesAndMarksModified()
    {
        var category = CreateCategory("Groceries");

        category.ChangeSortOrder(4, UserId);

        Assert.Equal(4, category.SortOrder);
        Assert.Equal(UserId, category.ModifiedBy);
    }

    [Fact]
    public void ChangeSortOrder_WhenUnchanged_DoesNotMarkModified()
    {
        var category = CreateCategory("Groceries");

        category.ChangeSortOrder(0, UserId);

        Assert.Null(category.ModifiedBy);
    }

    [Fact]
    public void Archive_WhenHasActiveChildren_Throws()
    {
        var category = CreateCategory("Everyday");

        var exception = Assert.Throws<InvalidOperationException>(
            () => category.Archive(UserId, hasActiveChildren: true));

        Assert.Contains("active children", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(category.IsDeleted);
    }

    [Fact]
    public void Archive_WhenLeaf_SoftDeletes()
    {
        var category = CreateCategory("Groceries");

        category.Archive(UserId, hasActiveChildren: false);

        Assert.True(category.IsDeleted);
        Assert.Equal(UserId, category.DeletedBy);
        Assert.NotNull(category.DeletedAt);
    }

    [Fact]
    public void Unarchive_WhenParentIsArchived_Throws()
    {
        var category = CreateCategory("Groceries");

        var exception = Assert.Throws<InvalidOperationException>(
            () => category.Unarchive(UserId, isParentArchived: true));

        Assert.Contains("parent", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static Category CreateCategory(
        string name,
        CategoryType type = CategoryType.Expense,
        Category? parent = null)
    {
        return Category.Create(
            CategoryName.Create(name),
            type,
            parent,
            color: null,
            sortOrder: 0,
            createdBy: UserId);
    }
}
