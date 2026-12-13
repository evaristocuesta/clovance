using Clovance.ApiService.Domain.Shared;

namespace Clovance.ApiService.Domain.Categories;

public sealed class CategoryName : ValueObject
{
    public const int MaxLength = 100;

    private CategoryName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static CategoryName Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Category name is required.", nameof(value));
        }

        var normalizedValue = value.Trim();

        if (normalizedValue.Length > MaxLength)
        {
            throw new ArgumentException(
                $"Category name cannot exceed {MaxLength} characters.",
                nameof(value));
        }

        return new CategoryName(normalizedValue);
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
