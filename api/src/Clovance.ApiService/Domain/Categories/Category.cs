using Clovance.ApiService.Domain.Shared;

namespace Clovance.ApiService.Domain.Categories;

public sealed class Category : SoftDeletableAuditableEntityBase<CategoryId>
{
    private Category()
    {
    }

    private Category(
        CategoryName name,
        CategoryType type,
        CategoryId? parentId,
        CategoryColor? color,
        int sortOrder,
        Guid createdBy)
    {
        Id = CategoryId.New();
        Name = name;
        Type = type;
        ParentId = parentId;
        Color = color;
        SortOrder = sortOrder;
        MarkAsCreated(createdBy);
    }

    public CategoryName Name { get; private set; } = null!;

    public CategoryType Type { get; private set; }

    public CategoryId? ParentId { get; private set; }

    public Category? Parent { get; private set; }

    public CategoryColor? Color { get; private set; }

    public int SortOrder { get; private set; }

    // PostgreSQL system column used as the optimistic concurrency token. The database
    // bumps it on every update to the row, so application code only ever reads it.
    public uint Xmin { get; private set; }

    public static Category Create(
        CategoryName name,
        CategoryType type,
        Category? parent,
        CategoryColor? color,
        int sortOrder,
        Guid createdBy)
    {
        EnsureParentIsValid(type, parent, selfId: null);

        return new Category(name, type, parent?.Id, color, sortOrder, createdBy);
    }

    public void Update(
        CategoryName name,
        Category? parent,
        CategoryColor? color,
        Guid modifiedBy)
    {
        EnsureParentIsValid(Type, parent, Id);

        Name = name;
        ParentId = parent?.Id;
        Color = color;
        MarkAsModified(modifiedBy);
    }

    public void ChangeSortOrder(int sortOrder, Guid modifiedBy)
    {
        if (SortOrder == sortOrder)
        {
            return;
        }

        SortOrder = sortOrder;
        MarkAsModified(modifiedBy);
    }

    /// <summary>
    /// Archives the category. A parent with active children must be archived after its
    /// children, otherwise the tree would contain orphaned subtrees.
    /// </summary>
    public void Archive(Guid deletedBy, bool hasActiveChildren)
    {
        if (hasActiveChildren)
        {
            throw new InvalidOperationException(
                "A category with active children cannot be archived.");
        }

        SoftDelete(deletedBy);
    }

    /// <summary>
    /// Restores the category. The parent must be restored first.
    /// </summary>
    public void Unarchive(Guid modifiedBy, bool isParentArchived)
    {
        if (isParentArchived)
        {
            throw new InvalidOperationException(
                "A category whose parent is archived cannot be restored.");
        }

        Restore(modifiedBy);
    }

    private static void EnsureParentIsValid(
        CategoryType type,
        Category? parent,
        CategoryId? selfId)
    {
        if (parent is null)
        {
            return;
        }

        if (selfId.HasValue && parent.Id == selfId.Value)
        {
            throw new InvalidOperationException("A category cannot be its own parent.");
        }

        if (parent.Type != type)
        {
            throw new InvalidOperationException(
                "A parent category must have the same type as its child.");
        }

        if (parent.ParentId is not null)
        {
            throw new InvalidOperationException(
                "Categories can only be nested one level deep.");
        }
    }
}
