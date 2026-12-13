using Clovance.ApiService.Domain.Categories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clovance.ApiService.Infrastructure.Database.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => CategoryId.Create(value))
            .ValueGeneratedNever();

        // xmin is a PostgreSQL system column, not a physical column of the table: Npgsql
        // recognises the name and leaves it out of migration operations. It changes on every
        // update to the row, which is what lets EF detect a lost update instead of silently
        // overwriting a concurrent change. Npgsql maps it to uint.
        builder.Property(x => x.Xmin)
            .HasColumnName("xmin")
            .IsConcurrencyToken()
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(x => x.Name)
            .HasConversion(name => name.Value, value => CategoryName.Create(value))
            .HasMaxLength(CategoryName.MaxLength)
            .IsRequired();

        builder.Property(x => x.Type)
            .HasConversion<string>() // save "Income"/"Expense" instead of 0/1, more readable in the DB
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Color)
            .HasConversion(
                color => color != null ? color.Value : null,
                value => value != null ? CategoryColor.Create(value) : null!)
            .HasMaxLength(CategoryColor.MaxLength)
            .IsRequired(false);

        builder.Property(x => x.SortOrder)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ModifiedBy)
            .HasMaxLength(100);

        builder.Property(x => x.DeletedBy)
            .HasMaxLength(100);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_categories_type_is_valid",
                "type IN ('Income', 'Expense')");
        });

        // The tree is rendered grouped by parent and ordered by SortOrder.
        builder.HasIndex(x => new { x.ParentId, x.SortOrder });

        // Filtered listings by type.
        builder.HasIndex(x => new { x.Type, x.ParentId });

        // Sibling names are unique among active rows. The handler also checks this
        // case-insensitively before saving, so the user gets a stable error code instead
        // of a raw database violation; the index is the last line of defence.
        builder.HasIndex(x => new { x.Type, x.ParentId, x.Name })
            .IsUnique()
            .HasFilter("is_deleted = false");

        builder.HasOne(x => x.Parent)
            .WithMany()
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
