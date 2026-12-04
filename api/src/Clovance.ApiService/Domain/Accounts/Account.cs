using Clovance.ApiService.Domain.Shared;

namespace Clovance.ApiService.Domain.Accounts;

public sealed class Account : SoftDeletableAuditableEntityBase<AccountId>
{
    private Account()
    {
    }

    private Account(AccountName name, AccountType type, Currency currency, Guid createdBy)
    {
        Id = AccountId.New();
        Name = name;
        Type = type;
        Currency = currency;
        MarkAsCreated(createdBy);
    }

    public AccountName Name { get; private set; } = null!;

    public AccountType Type { get; private set; } = AccountType.Checking;

    public Currency Currency { get; private set; } = null!;

    // PostgreSQL system column used as the optimistic concurrency token. The database
    // bumps it on every update to the row, so application code only ever reads it.
    public uint Xmin { get; private set; }

    public static Account Create(AccountName name, AccountType type, Currency currency, Guid createdBy)
    {
        return new Account(name, type, currency, createdBy);
    }

    public static Account Create(string name, AccountType type, string currency, Guid createdBy)
    {
        return new Account(AccountName.Create(name), type, Currency.Create(currency), createdBy);
    }

    public void Rename(AccountName name, Guid modifiedBy)
    {
        if (Name.Equals(name))
        {
            return;
        }

        Name = name;
        MarkAsModified(modifiedBy);
    }

    public void Rename(string name, Guid modifiedBy)
    {
        Rename(AccountName.Create(name), modifiedBy);
    }

    public void ChangeType(AccountType type, Guid modifiedBy)
    {
        if (Type == type)
        {
            return;
        }
        
        Type = type;
        MarkAsModified(modifiedBy);
    }

    public void ChangeCurrency(Currency currency, Guid modifiedBy)
    {
        if (Currency.Equals(currency))
        {
            return;
        }

        Currency = currency;
        MarkAsModified(modifiedBy);
    }

    public void ChangeCurrency(string currency, Guid modifiedBy)
    {
        ChangeCurrency(Currency.Create(currency), modifiedBy);
    }

    public bool IsLiability => Type == AccountType.CreditCard || Type == AccountType.Loan || Type == AccountType.Mortgage;

    public bool IsAsset => !IsLiability;

    public bool CanBeUsedForIncomeOrExpense => IsAsset || Type == AccountType.CreditCard;

    public bool CanBeUsedForTransfer => IsAsset;

    public bool CanBeUsedForFromLoanPayment => IsAsset || Type == AccountType.CreditCard;

    public bool CanBeUsedForToLoanPayment => IsLiability;

    /// <summary>
    /// A loan or mortgage is a debt that gets paid down, so its opening balance must be zero or
    /// negative. A positive one would be stored as income and would grow every time the debt is
    /// paid. A credit card is deliberately exempt: a positive balance there is a real credit in
    /// your favour, and asset accounts can legitimately start overdrawn.
    /// </summary>
    public bool IsValidOpeningBalance(decimal amount) =>
        Type is not (AccountType.Loan or AccountType.Mortgage) || amount <= 0;
}
