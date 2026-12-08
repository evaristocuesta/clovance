using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clovance.ApiService.Infrastructure.Database.Configurations;

public sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => TransactionId.Create(value))
            .ValueGeneratedNever();

        // xmin is a PostgreSQL system column, not a physical column of the table: Npgsql
        // recognises the name and leaves it out of migration operations. It changes on every
        // update to the row, which is what lets EF detect a lost update instead of silently
        // overwriting a concurrent change. Npgsql maps it to uint.
        builder.Property(x => x.Xmin)
            .HasColumnName("xmin")
            .IsConcurrencyToken()
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(x => x.AccountId)
            .HasConversion(id => id.Value, value => AccountId.Create(value))
            .IsRequired();

        builder.Property(x => x.Amount)
            .HasConversion(amount => amount.Value, value => TransactionAmount.Create(value))
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.PrincipalAmount)
            .HasConversion(
                principalAmount => principalAmount != null ? principalAmount.Value : (decimal?)null,
                value => value.HasValue ? TransactionPrincipalAmount.Create(value.Value) : null!)
            .HasPrecision(18, 2)
            .IsRequired(false);

        builder.Property(t => t.Type)
            .HasConversion<string>() // save "Income"/"Expense"/"Transfer"/"LoanPayment"/"OpeningBalance" instead of 0/1/2/3/4, more readable in the DB
            .HasMaxLength(20)
            .IsRequired();

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_transactions_type_is_valid",
                "type IN ('Income', 'Expense', 'Transfer', 'LoanPayment', 'OpeningBalance')");

            t.HasCheckConstraint(
                "ck_transactions_amount_sign_matches_type",
                "(type = 'Income' AND amount > 0) OR " +
                "(type = 'Expense' AND amount < 0) OR " +
                "(type = 'Transfer' AND amount <> 0) OR " +
                "(type = 'LoanPayment' AND amount <> 0) OR " +
                "(type = 'OpeningBalance')");
        });

        builder.Property(x => x.Description)
            .HasConversion(description => description.Value, value => TransactionDescription.Create(value))
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(x => x.Date)
            .HasConversion(date => date.Value, value => TransactionDate.Create(value))
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ModifiedBy)
            .HasMaxLength(100);

        builder.HasIndex(x => new { x.AccountId, x.Date });

        builder.Property(x => x.CategoryId)
            .HasConversion(
                id => id != null ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? CategoryId.Create(value.Value) : (CategoryId?)null)
            .IsRequired(false);

        builder.HasIndex(x => x.CategoryId);

        // The description search index is a functional trigram index over the accent- and
        // case-insensitive expression. EF Core cannot model expression indexes, so it is
        // created in AddAccentInsensitiveDescriptionSearch instead of here.

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Transaction>()
            .WithOne()
            .HasForeignKey<Transaction>(t => t.RelatedTransactionId);
    }
}
