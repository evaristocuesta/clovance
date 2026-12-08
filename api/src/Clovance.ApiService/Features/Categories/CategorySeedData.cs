using Clovance.ApiService.Domain.Categories;

namespace Clovance.ApiService.Features.Categories;

/// <summary>
/// Starter category tree. The setup creates it in the requested language for new installs;
/// the startup backfill uses it for existing installs that upgrade. Only this seed is
/// localized: once created the names are user data and are never retranslated.
/// </summary>
internal static class CategorySeedData
{
    private sealed record SeedCategory(string Name, string? Color, string[] Children);

    private static readonly IReadOnlyList<SeedCategory> EnglishExpense =
    [
        new("Everyday", "#22C55E", ["Groceries", "Dining out", "Transport", "Shopping"]),
        new("Home", "#3B82F6", ["Rent/Mortgage", "Utilities", "Maintenance"]),
        new("Health", "#EC4899", ["Pharmacy", "Doctor", "Insurance"]),
        new("Leisure", "#8B5CF6", ["Entertainment", "Subscriptions", "Travel"]),
        new("Financial", "#64748B", ["Fees", "Taxes"]),
        new("Other", "#94A3B8", [])
    ];

    private static readonly IReadOnlyList<SeedCategory> SpanishExpense =
    [
        new("Día a día", "#22C55E", ["Supermercado", "Restaurantes", "Transporte", "Compras"]),
        new("Hogar", "#3B82F6", ["Alquiler/Hipoteca", "Suministros", "Mantenimiento"]),
        new("Salud", "#EC4899", ["Farmacia", "Médico", "Seguros"]),
        new("Ocio", "#8B5CF6", ["Entretenimiento", "Suscripciones", "Viajes"]),
        new("Finanzas", "#64748B", ["Comisiones", "Impuestos"]),
        new("Otros", "#94A3B8", [])
    ];

    private static readonly IReadOnlyList<SeedCategory> EnglishIncome =
    [
        new("Salary", "#22C55E", []),
        new("Freelance", "#3B82F6", []),
        new("Investments", "#8B5CF6", []),
        new("Gifts", "#EC4899", []),
        new("Other", "#94A3B8", [])
    ];

    private static readonly IReadOnlyList<SeedCategory> SpanishIncome =
    [
        new("Salario", "#22C55E", []),
        new("Freelance", "#3B82F6", []),
        new("Inversiones", "#8B5CF6", []),
        new("Regalos", "#EC4899", []),
        new("Otros", "#94A3B8", [])
    ];

    public static IReadOnlyList<Category> Create(string language, Guid createdBy)
    {
        var isSpanish = language.StartsWith("es", StringComparison.OrdinalIgnoreCase);
        var categories = new List<Category>();

        AddTree(
            categories,
            isSpanish ? SpanishExpense : EnglishExpense,
            CategoryType.Expense,
            createdBy);

        AddTree(
            categories,
            isSpanish ? SpanishIncome : EnglishIncome,
            CategoryType.Income,
            createdBy);

        return categories;
    }

    private static void AddTree(
        List<Category> categories,
        IReadOnlyList<SeedCategory> seed,
        CategoryType type,
        Guid createdBy)
    {
        for (var rootIndex = 0; rootIndex < seed.Count; rootIndex++)
        {
            var rootSeed = seed[rootIndex];

            var root = Category.Create(
                CategoryName.Create(rootSeed.Name),
                type,
                parent: null,
                color: rootSeed.Color is null ? null : CategoryColor.Create(rootSeed.Color),
                sortOrder: rootIndex,
                createdBy);

            categories.Add(root);

            for (var childIndex = 0; childIndex < rootSeed.Children.Length; childIndex++)
            {
                var child = Category.Create(
                    CategoryName.Create(rootSeed.Children[childIndex]),
                    type,
                    root,
                    color: null,
                    sortOrder: childIndex,
                    createdBy);

                categories.Add(child);
            }
        }
    }
}
