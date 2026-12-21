using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Shared;
using Clovance.ApiService.Domain.Transactions;

namespace Clovance.ApiService.Domain.RecurringTransactions;

public sealed class RecurringTransaction : AuditableEntityBase<RecurringTransactionId>
{
    private RecurringTransaction()
    {
    }

    private RecurringTransaction(
        TransactionType type,
        TransactionDescription description,
        TransactionAmount amount,
        TransactionPrincipalAmount? principalAmount,
        AccountId accountId,
        AccountId? toAccountId,
        CategoryId? categoryId,
        RecurringFrequency frequency,
        int interval,
        DateOnly startDate,
        DateOnly? endDate,
        DateOnly? nextOccurrenceDate,
        RecurringTransactionStatus status,
        Guid createdBy)
    {
        Id = RecurringTransactionId.New();
        Type = type;
        Description = description;
        Amount = amount;
        PrincipalAmount = principalAmount;
        AccountId = accountId;
        ToAccountId = toAccountId;
        CategoryId = categoryId;
        Frequency = frequency;
        Interval = interval;
        StartDate = startDate;
        EndDate = endDate;
        NextOccurrenceDate = nextOccurrenceDate;
        Status = status;
        MarkAsCreated(createdBy);
    }

    public TransactionType Type { get; private set; }

    public TransactionDescription Description { get; private set; } = null!;

    /// <summary>Positive magnitude of the amount. The sign is applied when generating the transaction.</summary>
    public TransactionAmount Amount { get; private set; } = null!;

    /// <summary>Positive principal amount for loan payments; null for the other types.</summary>
    public TransactionPrincipalAmount? PrincipalAmount { get; private set; }

    /// <summary>Source account for every type; also the only account for income/expense.</summary>
    public AccountId AccountId { get; private set; }

    public AccountId? ToAccountId { get; private set; }

    public CategoryId? CategoryId { get; private set; }

    public RecurringFrequency Frequency { get; private set; }

    public int Interval { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateOnly? EndDate { get; private set; }

    public DateOnly? LastGeneratedDate { get; private set; }

    public DateOnly? NextOccurrenceDate { get; private set; }

    public RecurringTransactionStatus Status { get; private set; }

    public string? LastErrorCode { get; private set; }

    // PostgreSQL system column used as the optimistic concurrency token.
    public uint Xmin { get; private set; }

    public static RecurringTransaction Create(
        TransactionType type,
        TransactionDescription description,
        TransactionAmount amount,
        TransactionPrincipalAmount? principalAmount,
        AccountId accountId,
        AccountId? toAccountId,
        CategoryId? categoryId,
        RecurringFrequency frequency,
        int interval,
        DateOnly startDate,
        DateOnly? endDate,
        DateOnly today,
        Guid createdBy)
    {
        ValidateTemplate(
            type,
            amount,
            principalAmount,
            accountId,
            toAccountId,
            categoryId,
            frequency,
            interval,
            startDate,
            endDate);

        var nextOccurrenceDate = RecurrenceCalculator.FindNextOccurrence(
            startDate,
            frequency,
            interval,
            endDate,
            today);

        var status = nextOccurrenceDate.HasValue
            ? RecurringTransactionStatus.Active
            : RecurringTransactionStatus.Completed;

        return new RecurringTransaction(
            type,
            description,
            amount,
            principalAmount,
            accountId,
            toAccountId,
            categoryId,
            frequency,
            interval,
            startDate,
            endDate,
            nextOccurrenceDate,
            status,
            createdBy);
    }

    public void Update(
        TransactionType type,
        TransactionDescription description,
        TransactionAmount amount,
        TransactionPrincipalAmount? principalAmount,
        AccountId accountId,
        AccountId? toAccountId,
        CategoryId? categoryId,
        RecurringFrequency frequency,
        int interval,
        DateOnly startDate,
        DateOnly? endDate,
        DateOnly today,
        Guid modifiedBy)
    {
        ValidateTemplate(
            type,
            amount,
            principalAmount,
            accountId,
            toAccountId,
            categoryId,
            frequency,
            interval,
            startDate,
            endDate);

        Type = type;
        Description = description;
        Amount = amount;
        PrincipalAmount = principalAmount;
        AccountId = accountId;
        ToAccountId = toAccountId;
        CategoryId = categoryId;
        Frequency = frequency;
        Interval = interval;
        StartDate = startDate;
        EndDate = endDate;

        // Editing must not regenerate dates that were already produced, and a future schedule
        // must not backfill dates before today.
        NextOccurrenceDate = RecurrenceCalculator.FindNextOccurrence(
            startDate,
            frequency,
            interval,
            endDate,
            NextSearchFrom(today, LastGeneratedDate));

        Status = NextOccurrenceDate.HasValue
            ? Status == RecurringTransactionStatus.Paused
                ? RecurringTransactionStatus.Paused
                : RecurringTransactionStatus.Active
            : RecurringTransactionStatus.Completed;

        LastErrorCode = null;
        MarkAsModified(modifiedBy);
    }

    public void Pause(Guid modifiedBy)
    {
        if (Status == RecurringTransactionStatus.Completed)
        {
            throw new InvalidOperationException("Completed recurring transactions cannot be paused.");
        }

        if (Status == RecurringTransactionStatus.Paused)
        {
            return;
        }

        Status = RecurringTransactionStatus.Paused;
        MarkAsModified(modifiedBy);
    }

    public void Resume(DateOnly today, Guid modifiedBy)
    {
        if (Status == RecurringTransactionStatus.Completed)
        {
            throw new InvalidOperationException("Completed recurring transactions cannot be resumed.");
        }

        if (Status == RecurringTransactionStatus.Active)
        {
            return;
        }

        NextOccurrenceDate = RecurrenceCalculator.FindNextOccurrence(
            StartDate,
            Frequency,
            Interval,
            EndDate,
            NextSearchFrom(today, LastGeneratedDate));

        Status = NextOccurrenceDate.HasValue
            ? RecurringTransactionStatus.Active
            : RecurringTransactionStatus.Completed;

        LastErrorCode = null;
        MarkAsModified(modifiedBy);
    }

    public void RecordGeneration(DateOnly occurrenceDate, Guid modifiedBy)
    {
        if (Status != RecurringTransactionStatus.Active)
        {
            throw new InvalidOperationException("Only active recurring transactions can generate occurrences.");
        }

        if (NextOccurrenceDate != occurrenceDate)
        {
            throw new InvalidOperationException("The occurrence date must match the next scheduled date.");
        }

        LastGeneratedDate = occurrenceDate;

        var nextSearchFrom = occurrenceDate == DateOnly.MaxValue
            ? DateOnly.MaxValue
            : occurrenceDate.AddDays(1);

        NextOccurrenceDate = RecurrenceCalculator.FindNextOccurrence(
            StartDate,
            Frequency,
            Interval,
            EndDate,
            nextSearchFrom);

        Status = NextOccurrenceDate.HasValue
            ? RecurringTransactionStatus.Active
            : RecurringTransactionStatus.Completed;

        LastErrorCode = null;
        MarkAsModified(modifiedBy);
    }

    public void MarkNeedsAttention(string errorCode, Guid modifiedBy)
    {
        if (Status == RecurringTransactionStatus.Completed)
        {
            throw new InvalidOperationException("Completed recurring transactions cannot need attention.");
        }

        if (string.IsNullOrWhiteSpace(errorCode))
        {
            throw new ArgumentException("Error code is required.", nameof(errorCode));
        }

        Status = RecurringTransactionStatus.NeedsAttention;
        LastErrorCode = errorCode;
        MarkAsModified(modifiedBy);
    }

    private static DateOnly NextSearchFrom(DateOnly today, DateOnly? lastGeneratedDate)
    {
        if (!lastGeneratedDate.HasValue)
        {
            return today;
        }

        if (lastGeneratedDate.Value == DateOnly.MaxValue)
        {
            return DateOnly.MaxValue;
        }

        var afterLastGenerated = lastGeneratedDate.Value.AddDays(1);
        return afterLastGenerated > today ? afterLastGenerated : today;
    }

    private static void ValidateTemplate(
        TransactionType type,
        TransactionAmount amount,
        TransactionPrincipalAmount? principalAmount,
        AccountId accountId,
        AccountId? toAccountId,
        CategoryId? categoryId,
        RecurringFrequency frequency,
        int interval,
        DateOnly startDate,
        DateOnly? endDate)
    {
        if (type is not (TransactionType.Income or TransactionType.Expense or TransactionType.Transfer or TransactionType.LoanPayment))
        {
            throw new InvalidOperationException("Opening balances cannot be recurring.");
        }

        if (accountId == default)
        {
            throw new ArgumentException("Account id cannot be empty.", nameof(accountId));
        }

        if (amount.Value <= 0)
        {
            throw new ArgumentException("Recurring amount must be greater than zero.", nameof(amount));
        }

        var isPaired = type is TransactionType.Transfer or TransactionType.LoanPayment;

        if (isPaired && (!toAccountId.HasValue || toAccountId.Value == accountId))
        {
            throw new InvalidOperationException("Paired recurring transactions need a different destination account.");
        }

        if (!isPaired && toAccountId.HasValue)
        {
            throw new InvalidOperationException("Only transfer and loan payment recurrences can have a destination account.");
        }

        if (type == TransactionType.Transfer && categoryId.HasValue)
        {
            throw new InvalidOperationException("Transfers cannot be categorized.");
        }

        if (type == TransactionType.LoanPayment)
        {
            if (principalAmount?.Value is not decimal principal || principal <= 0 || principal > amount.Value)
            {
                throw new InvalidOperationException(
                    "Principal amount must be greater than zero and less than or equal to the total amount.");
            }
        }
        else if (principalAmount?.Value.HasValue == true)
        {
            throw new InvalidOperationException("Principal amount can only be set for loan payment recurrences.");
        }

        if (!Enum.IsDefined(frequency))
        {
            throw new ArgumentOutOfRangeException(nameof(frequency), "Recurring frequency is invalid.");
        }

        if (interval < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(interval), "Interval must be at least 1.");
        }

        if (endDate.HasValue && endDate.Value < startDate)
        {
            throw new ArgumentException("End date cannot be earlier than start date.", nameof(endDate));
        }
    }
}

