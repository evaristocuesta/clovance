using Clovance.ApiService.Domain.Shared;

namespace Clovance.ApiService.Domain.Categories;

public sealed class CategoryColor : ValueObject
{
    public const int MaxLength = 7;

    private CategoryColor(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static CategoryColor Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Category color is required.", nameof(value));
        }

        var normalizedValue = value.Trim();

        if (normalizedValue.Length != MaxLength ||
            normalizedValue[0] != '#' ||
            !normalizedValue[1..].All(char.IsAsciiHexDigit))
        {
            throw new ArgumentException(
                "Category color must use the #RRGGBB format.",
                nameof(value));
        }

        return new CategoryColor(normalizedValue);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString()
    {
        return Value;
    }
}
