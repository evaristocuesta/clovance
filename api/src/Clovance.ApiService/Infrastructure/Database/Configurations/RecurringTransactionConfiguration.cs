using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clovance.ApiService.Infrastructure.Database.Configurations;

public sealed class RecurringTransactionConfiguration : IEntityTypeConfiguration<RecurringTransaction>
{
    public void Configure(EntityTypeBuilder<RecurringTransaction> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => RecurringTransactionId.Create(value))
            .ValueGeneratedNever();

        builder.Property(x => x.Xmin)
            .HasColumnName("xmin")
            .IsConcurrencyToken()
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(x => x.Type)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasConversion(description => description.Value, value => TransactionDescription.Create(value))
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(x => x.Amount)
            .HasConversion(amount => amount.Value, value => TransactionAmount.Create(value))
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.PrincipalAmount)
            .HasConversion(
                principalAmount => principalAmount != null ? principalAmount.Value : (decimal?)null,
                value => value.HasValue ? TransactionPrincipalAmount.Create(value.Value) : null)
            .HasPrecision(18, 2)
            .IsRequired(false);

        builder.Property(x => x.AccountId)
            .HasConversion(id => id.Value, value => AccountId.Create(value))
            .IsRequired();

        builder.Property(x => x.ToAccountId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? AccountId.Create(value.Value) : (AccountId?)null)
            .IsRequired(false);

        builder.Property(x => x.CategoryId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? CategoryId.Create(value.Value) : (CategoryId?)null)
            .IsRequired(false);

        builder.Property(x => x.Frequency)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Interval)
            .IsRequired();

        builder.Property(x => x.StartDate)
            .IsRequired();

        builder.Property(x => x.EndDate)
            .IsRequired(false);

        builder.Property(x => x.LastGeneratedDate)
            .IsRequired(false);

        builder.Property(x => x.NextOccurrenceDate)
            .IsRequired(false);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.LastErrorCode)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ModifiedBy)
            .HasMaxLength(100);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_recurring_transactions_type_is_valid",
                "type IN ('Income', 'Expense', 'Transfer', 'LoanPayment')");

            t.HasCheckConstraint(
                "ck_recurring_transactions_amount_positive",
                "amount > 0");

            t.HasCheckConstraint(
                "ck_recurring_transactions_principal_amount_valid",
                "(type = 'LoanPayment' AND principal_amount > 0 AND principal_amount <= amount) " +
                "OR (type <> 'LoanPayment' AND principal_amount IS NULL)");

            t.HasCheckConstraint(
                "ck_recurring_transactions_accounts_valid",
                "((type IN ('Transfer', 'LoanPayment') AND to_account_id IS NOT NULL AND to_account_id <> account_id) " +
                "OR (type IN ('Income', 'Expense') AND to_account_id IS NULL))");

            t.HasCheckConstraint(
                "ck_recurring_transactions_transfer_without_category",
                "type <> 'Transfer' OR category_id IS NULL");

            t.HasCheckConstraint(
                "ck_recurring_transactions_frequency_is_valid",
                "frequency IN ('Daily', 'Weekly', 'Monthly', 'Yearly')");

            t.HasCheckConstraint(
                "ck_recurring_transactions_interval_positive",
                "interval > 0");

            t.HasCheckConstraint(
                "ck_recurring_transactions_end_date_valid",
                "end_date IS NULL OR end_date >= start_date");

            t.HasCheckConstraint(
                "ck_recurring_transactions_status_is_valid",
                "status IN ('Active', 'Paused', 'NeedsAttention', 'Completed')");
        });

        builder.HasIndex(x => new { x.Status, x.NextOccurrenceDate });
        builder.HasIndex(x => x.AccountId);
        builder.HasIndex(x => x.ToAccountId);
        builder.HasIndex(x => x.CategoryId);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => x.ToAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
