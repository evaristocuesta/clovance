using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Categories.CreateCategory;
using Clovance.ApiService.Features.Categories.ReorderCategories;
using Clovance.ApiService.Features.Categories.UpdateCategory;
using Clovance.ApiService.Shared;

namespace Clovance.UnitTests.Features.Categories;

public class CategoryValidatorTests
{
    [Fact]
    public void CreateCategory_WhenValid_IsValid()
    {
        var validator = new CreateCategoryValidator();

        var result = validator.Validate(
            new CreateCategoryCommand("Groceries", CategoryType.Expense, null, "#22C55E"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateCategory_WhenNameIsEmpty_ReturnsRequiredCode(string name)
    {
        var validator = new CreateCategoryValidator();

        var result = validator.Validate(
            new CreateCategoryCommand(name, CategoryType.Expense, null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Categories.CategoryNameRequired);
    }

    [Fact]
    public void CreateCategory_WhenNameIsTooLong_ReturnsMaxLengthCode()
    {
        var validator = new CreateCategoryValidator();

        var result = validator.Validate(
            new CreateCategoryCommand(new string('a', 101), CategoryType.Expense, null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Categories.CategoryNameMaxLength);
    }

    [Fact]
    public void CreateCategory_WhenTypeIsUndefined_ReturnsTypeInvalidCode()
    {
        var validator = new CreateCategoryValidator();

        var result = validator.Validate(
            new CreateCategoryCommand("Groceries", (CategoryType)99, null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Categories.CategoryTypeInvalid);
    }

    [Fact]
    public void CreateCategory_WhenColorIsInvalid_ReturnsColorInvalidCode()
    {
        var validator = new CreateCategoryValidator();

        var result = validator.Validate(
            new CreateCategoryCommand("Groceries", CategoryType.Expense, null, "green"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Categories.CategoryColorInvalid);
    }

    [Fact]
    public void UpdateCategory_WhenValid_IsValid()
    {
        var validator = new UpdateCategoryValidator();

        var result = validator.Validate(
            new UpdateCategoryCommand(Guid.NewGuid(), "Groceries", null, null, 0u));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateCategory_WhenIdIsEmpty_ReturnsIdRequiredCode()
    {
        var validator = new UpdateCategoryValidator();

        var result = validator.Validate(
            new UpdateCategoryCommand(Guid.Empty, "Groceries", null, null, 0u));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Categories.CategoryIdRequired);
    }

    [Fact]
    public void Reorder_WhenValid_IsValid()
    {
        var validator = new ReorderCategoriesValidator();

        var result = validator.Validate(
            new ReorderCategoriesCommand([new CategoryOrderItem(Guid.NewGuid(), 1)]));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Reorder_WhenItemsAreEmpty_ReturnsItemsRequiredCode()
    {
        var validator = new ReorderCategoriesValidator();

        var result = validator.Validate(new ReorderCategoriesCommand([]));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Categories.ReorderItemsRequired);
    }

    [Fact]
    public void Reorder_WhenSortOrderIsNegative_ReturnsInvalidCode()
    {
        var validator = new ReorderCategoriesValidator();

        var result = validator.Validate(
            new ReorderCategoriesCommand([new CategoryOrderItem(Guid.NewGuid(), -1)]));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Categories.ReorderSortOrderInvalid);
    }
}
