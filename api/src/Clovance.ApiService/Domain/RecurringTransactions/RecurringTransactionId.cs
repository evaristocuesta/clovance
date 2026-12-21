namespace Clovance.ApiService.Domain.RecurringTransactions;

public readonly record struct RecurringTransactionId(Guid Value)
{
    public static RecurringTransactionId New()
    {
        return new RecurringTransactionId(Guid.CreateVersion7());
    }

    public static RecurringTransactionId Create(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Recurring transaction id cannot be empty.", nameof(value));
        }

        return new RecurringTransactionId(value);
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
