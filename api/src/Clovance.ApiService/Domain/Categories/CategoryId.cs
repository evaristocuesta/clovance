namespace Clovance.ApiService.Domain.Categories;

public readonly record struct CategoryId(Guid Value)
{
    public static CategoryId New()
    {
        return new CategoryId(Guid.CreateVersion7());
    }

    public static CategoryId Create(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Category id cannot be empty.", nameof(value));
        }

        return new CategoryId(value);
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
