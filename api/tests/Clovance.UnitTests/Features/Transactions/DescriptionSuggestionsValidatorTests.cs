using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Transactions.DescriptionSuggestions;
using Clovance.ApiService.Shared;

namespace Clovance.UnitTests.Features.Transactions;

public class DescriptionSuggestionsValidatorTests
{
    private readonly DescriptionSuggestionsValidator _validator = new();

    [Fact]
    public void Validate_WhenQueryIsValid_ReturnsValid()
    {
        var result = _validator.Validate(
            new DescriptionSuggestionsQuery("merc", TransactionType.Expense, 8));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("m")]
    [InlineData("   ")]
    public void Validate_WhenQueryIsTooShort_ReturnsTooShortError(string query)
    {
        var result = _validator.Validate(new DescriptionSuggestionsQuery(query, null, 8));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Transactions.DescriptionQueryTooShort);
    }

    [Fact]
    public void Validate_WhenQueryExceedsMaxLength_ReturnsMaxLengthError()
    {
        var result = _validator.Validate(
            new DescriptionSuggestionsQuery(new string('a', 251), null, 8));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Transactions.DescriptionMaxLength);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void Validate_WhenLimitIsOutOfRange_ReturnsLimitError(int limit)
    {
        var result = _validator.Validate(new DescriptionSuggestionsQuery("merc", null, limit));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.ErrorCode == ErrorCodes.Transactions.DescriptionSuggestionsLimitInvalidRange);
    }

    [Fact]
    public void Validate_WhenTypeIsNotDefined_ReturnsTypeError()
    {
        var result = _validator.Validate(
            new DescriptionSuggestionsQuery("merc", (TransactionType)999, 8));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Transactions.TypeInvalid);
    }

    [Fact]
    public void Validate_WhenIncludeAllTypesAndTypeAreBothSet_ReturnsTypeError()
    {
        var result = _validator.Validate(
            new DescriptionSuggestionsQuery("merc", TransactionType.Expense, 8, IncludeAllTypes: true));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Transactions.TypeInvalid);
    }

    [Fact]
    public void Validate_WhenIncludeAllTypesIsSetWithoutType_ReturnsValid()
    {
        var result = _validator.Validate(
            new DescriptionSuggestionsQuery("merc", null, 8, IncludeAllTypes: true));

        Assert.True(result.IsValid);
    }
}
