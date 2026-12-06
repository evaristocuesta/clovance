using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Transactions;

namespace Clovance.UnitTests.Domain.Transactions;

public class TransactionTests
{
    [Fact]
    public void Create_SetsRequiredDataAndAudit()
    {
        var userId = Guid.CreateVersion7();
        var accountId = AccountId.New();

        var transaction = Transaction.Create(
            TransactionAmount.Create(-20.50m),
            TransactionType.Expense,
            TransactionDescription.Create("Dinner"),
            accountId,
            TransactionDate.Create(DateOnly.FromDateTime(DateTime.UtcNow)),
            userId);

        Assert.NotEqual(default, transaction.Id);
        Assert.Equal(accountId, transaction.AccountId);
        Assert.Equal(userId, transaction.CreatedBy);
        Assert.True(transaction.CreatedAt <= DateTimeOffset.UtcNow);
    }

    [Fact]
    public void Create_WithDefaultAccountId_ThrowsArgumentException()
    {
        var userId = Guid.CreateVersion7();

        var action = () => Transaction.Create(
            TransactionAmount.Create(10m),
            TransactionType.Income,
            TransactionDescription.Create("Salary"),
            default,
            TransactionDate.Create(DateOnly.FromDateTime(DateTime.UtcNow)),
            userId);

        Assert.Throws<ArgumentException>(action);
    }

    [Fact]
    public void Create_WithInvalidAmountForType_ThrowsInvalidOperationException()
    {
        var userId = Guid.CreateVersion7();

        var action = () => Transaction.Create(
            TransactionAmount.Create(20m),
            TransactionType.Expense,
            TransactionDescription.Create("Groceries"),
            AccountId.New(),
            TransactionDate.Create(DateOnly.FromDateTime(DateTime.UtcNow)),
            userId);

        Assert.Throws<InvalidOperationException>(action);
    }

    [Fact]
    public void CreateTransfer_CreatesMatchingFromAndToTransactions()
    {
        var userId = Guid.CreateVersion7();
        var fromAccountId = Guid.NewGuid();
        var toAccountId = Guid.NewGuid();

        var transfer = Transaction.CreateTransfer(
            150m,
            "House rent",
            fromAccountId,
            toAccountId,
            DateOnly.FromDateTime(DateTime.UtcNow),
            userId);

        Assert.Equal(TransactionType.Transfer, transfer.From.Type);
        Assert.Equal(TransactionType.Transfer, transfer.To.Type);
        Assert.Equal(-150m, transfer.From.Amount.Value);
        Assert.Equal(150m, transfer.To.Amount.Value);
        Assert.Equal("House rent", transfer.From.Description.Value);
        Assert.Equal("House rent", transfer.To.Description.Value);
    }

    [Fact]
    public void CreateLoanPayment_WithValidPrincipal_CreatesPairOfTransactions()
    {
        var userId = Guid.CreateVersion7();

        var loanPayment = Transaction.CreateLoanPayment(
            100m,
            30m,
            "Mortgage payment",
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.UtcNow),
            userId);

        Assert.Equal(TransactionType.LoanPayment, loanPayment.From.Type);
        Assert.Equal(TransactionType.LoanPayment, loanPayment.To.Type);
        Assert.Equal(-100m, loanPayment.From.Amount.Value);
        Assert.Equal(30m, loanPayment.To.Amount.Value);
        Assert.Equal(-30m, loanPayment.From.PrincipalAmount.Value);
        Assert.Null(loanPayment.To.PrincipalAmount.Value);
    }

    [Fact]
    public void CreateLoanPayment_WithPrincipalOutOfRange_ThrowsArgumentException()
    {
        var userId = Guid.CreateVersion7();

        var action = () => Transaction.CreateLoanPayment(
            100m,
            150m,
            "Loan payment",
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.UtcNow),
            userId);

        Assert.Throws<ArgumentException>(action);
    }

    [Fact]
    public void ChangePrincipalAmount_WhenTransactionIsLoanPayment_UpdatesPrincipalAndAudit()
    {
        var userId = Guid.CreateVersion7();
        var loanPayment = Transaction.CreateLoanPayment(
            100m,
            30m,
            "Mortgage payment",
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.UtcNow),
            userId);

        loanPayment.From.ChangePrincipalAmount(TransactionPrincipalAmount.Create(-25m), userId);

        Assert.Equal(-25m, loanPayment.From.PrincipalAmount.Value);
        Assert.Equal(userId, loanPayment.From.ModifiedBy);
        Assert.NotNull(loanPayment.From.ModifiedAt);
    }

    [Fact]
    public void ChangePrincipalAmount_WhenTransactionIsNotLoanPayment_ThrowsInvalidOperationException()
    {
        var userId = Guid.CreateVersion7();
        var transaction = Transaction.Create(
            TransactionAmount.Create(10m),
            TransactionType.Income,
            TransactionDescription.Create("Salary"),
            AccountId.New(),
            TransactionDate.Create(DateOnly.FromDateTime(DateTime.UtcNow)),
            userId);

        var action = () => transaction.ChangePrincipalAmount(TransactionPrincipalAmount.Create(5m), userId);

        Assert.Throws<InvalidOperationException>(action);
    }

    [Fact]
    public void MoveToAccount_WithEmptyAccountId_ThrowsArgumentException()
    {
        var userId = Guid.CreateVersion7();
        var transaction = Transaction.Create(
            TransactionAmount.Create(10m),
            TransactionType.Income,
            TransactionDescription.Create("Salary"),
            AccountId.New(),
            TransactionDate.Create(DateOnly.FromDateTime(DateTime.UtcNow)),
            userId);

        var action = () => transaction.MoveToAccount(default, userId);

        Assert.Throws<ArgumentException>(action);
    }

    [Fact]
    public void ChangeDescription_UpdatesDescriptionAndAudit()
    {
        var userId = Guid.CreateVersion7();

        var transaction = Transaction.Create(
            TransactionAmount.Create(10m),
            TransactionType.Income,
            TransactionDescription.Create("Old"),
            AccountId.New(),
            TransactionDate.Create(DateOnly.FromDateTime(DateTime.UtcNow)),
            userId);

        transaction.ChangeDescription(TransactionDescription.Create("New"), userId);

        Assert.Equal("New", transaction.Description.Value);
        Assert.Equal(userId, transaction.ModifiedBy);
        Assert.NotNull(transaction.ModifiedAt);
    }

    [Theory]
    [InlineData(TransactionType.Income, 100)]
    [InlineData(TransactionType.Expense, -100)]
    [InlineData(TransactionType.Transfer, 100)]
    [InlineData(TransactionType.LoanPayment, 100)]
    [InlineData(TransactionType.OpeningBalance, 100)]
    public void ChangeType_WithSameType_IsNoOp(TransactionType type, int amount)
    {
        var transaction = CreateTransactionOfType(type, amount);

        transaction.ChangeType(type, Guid.CreateVersion7());

        Assert.Equal(type, transaction.Type);
        Assert.Equal(amount, transaction.Amount.Value);
        Assert.Null(transaction.ModifiedBy);
    }

    [Theory]
    [InlineData(TransactionType.Income, TransactionType.Expense, 120)]
    [InlineData(TransactionType.Expense, TransactionType.Income, -120)]
    public void ChangeType_BetweenIncomeAndExpense_FlipsTypeAndSign(
        TransactionType stored,
        TransactionType requested,
        int amount)
    {
        var userId = Guid.CreateVersion7();
        var transaction = CreateTransactionOfType(stored, amount);

        transaction.ChangeType(requested, userId);

        Assert.Equal(requested, transaction.Type);
        Assert.Equal(-amount, transaction.Amount.Value);
        Assert.Equal(userId, transaction.ModifiedBy);
    }

    [Theory]
    [InlineData(TransactionType.Income, TransactionType.OpeningBalance)]
    [InlineData(TransactionType.Income, TransactionType.Transfer)]
    [InlineData(TransactionType.Income, TransactionType.LoanPayment)]
    [InlineData(TransactionType.Expense, TransactionType.OpeningBalance)]
    [InlineData(TransactionType.Expense, TransactionType.Transfer)]
    [InlineData(TransactionType.Expense, TransactionType.LoanPayment)]
    [InlineData(TransactionType.OpeningBalance, TransactionType.Income)]
    [InlineData(TransactionType.OpeningBalance, TransactionType.Expense)]
    [InlineData(TransactionType.OpeningBalance, TransactionType.Transfer)]
    [InlineData(TransactionType.OpeningBalance, TransactionType.LoanPayment)]
    [InlineData(TransactionType.Transfer, TransactionType.Income)]
    [InlineData(TransactionType.Transfer, TransactionType.Expense)]
    [InlineData(TransactionType.Transfer, TransactionType.LoanPayment)]
    [InlineData(TransactionType.Transfer, TransactionType.OpeningBalance)]
    [InlineData(TransactionType.LoanPayment, TransactionType.Income)]
    [InlineData(TransactionType.LoanPayment, TransactionType.Expense)]
    [InlineData(TransactionType.LoanPayment, TransactionType.Transfer)]
    [InlineData(TransactionType.LoanPayment, TransactionType.OpeningBalance)]
    public void ChangeType_WithAnyOtherTransition_ThrowsAndLeavesTypeUnchanged(TransactionType stored, TransactionType requested)
    {
        var transaction = CreateTransactionOfType(stored, stored == TransactionType.Expense ? -100 : 100);

        var action = () => transaction.ChangeType(requested, Guid.CreateVersion7());

        Assert.Throws<InvalidOperationException>(action);
        Assert.Equal(stored, transaction.Type);
    }

    private static Transaction CreateTransactionOfType(TransactionType type, decimal amount) =>
        Transaction.Create(
            amount,
            type,
            "Transaction",
            AccountId.New().Value,
            new DateOnly(2025, 1, 15),
            Guid.CreateVersion7());
}
