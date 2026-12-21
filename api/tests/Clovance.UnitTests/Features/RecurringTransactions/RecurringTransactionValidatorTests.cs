using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.RecurringTransactions.CreateRecurringTransaction;
using Clovance.ApiService.Features.RecurringTransactions.UpdateRecurringTransaction;
using Clovance.ApiService.Shared;

namespace Clovance.UnitTests.Features.RecurringTransactions;

public class RecurringTransactionValidatorTests
{
    private readonly CreateRecurringTransactionValidator _createValidator = new();
    private readonly UpdateRecurringTransactionValidator _updateValidator = new();

    private static CreateRecurringTransactionCommand ValidCreate(
        TransactionType type = TransactionType.Expense,
        decimal amount = 100m,
        decimal? principalAmount = null,
        Guid? accountId = null,
        Guid? toAccountId = null,
        RecurringFrequency frequency = RecurringFrequency.Monthly,
        int interval = 1,
        DateOnly? startDate = null,
        DateOnly? endDate = null) =>
        new(
            type,
            "Rent",
            amount,
            principalAmount,
            accountId ?? Guid.CreateVersion7(),
            toAccountId,
            null,
            frequency,
            interval,
            startDate ?? new DateOnly(2026, 3, 1),
            endDate);

    [Fact]
    public void Create_WhenValid_ReturnsValid()
    {
        Assert.True(_createValidator.Validate(ValidCreate()).IsValid);
    }

    [Theory]
    [InlineData(TransactionType.OpeningBalance)]
    public void Create_WhenTypeUnsupported_ReturnsTypeError(TransactionType type)
    {
        var result = _createValidator.Validate(ValidCreate(type: type));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.RecurringTransactions.TypeInvalid);
    }

    [Fact]
    public void Create_WhenTransferLacksDestination_ReturnsRequiredError()
    {
        var result = _createValidator.Validate(ValidCreate(type: TransactionType.Transfer));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Accounts.AccountIdRequired);
    }

    [Fact]
    public void Create_WhenTransferAccountsAreEqual_ReturnsDifferentAccountsError()
    {
        var accountId = Guid.CreateVersion7();
        var result = _createValidator.Validate(
            ValidCreate(type: TransactionType.Transfer, accountId: accountId, toAccountId: accountId));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Transactions.AccountsMustBeDifferent);
    }

    [Fact]
    public void Create_WhenLoanPaymentLacksPrincipal_ReturnsPrincipalRequired()
    {
        var result = _createValidator.Validate(ValidCreate(type: TransactionType.LoanPayment, toAccountId: Guid.CreateVersion7()));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Transactions.PrincipalAmountRequired);
    }

    [Fact]
    public void Create_WhenLoanPrincipalExceedsAmount_ReturnsPrincipalRangeError()
    {
        var result = _createValidator.Validate(
            ValidCreate(type: TransactionType.LoanPayment, amount: 100m, principalAmount: 150m, toAccountId: Guid.CreateVersion7()));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.ErrorCode == ErrorCodes.Transactions.PrincipalAmountMustBeLessThanOrEqualToAmount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WhenAmountIsNotPositive_ReturnsAmountError(decimal amount)
    {
        var result = _createValidator.Validate(ValidCreate(amount: amount));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.Transactions.AmountInvalid);
    }

    [Fact]
    public void Create_WhenIntervalIsLessThanOne_ReturnsIntervalError()
    {
        var result = _createValidator.Validate(ValidCreate(interval: 0));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.RecurringTransactions.IntervalInvalid);
    }

    [Fact]
    public void Create_WhenStartDateIsMissing_ReturnsStartDateRequired()
    {
        var result = _createValidator.Validate(
            ValidCreate(startDate: DateOnly.MinValue));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.RecurringTransactions.StartDateRequired);
    }

    [Fact]
    public void Create_WhenEndDateIsBeforeStart_ReturnsRangeError()
    {
        var result = _createValidator.Validate(
            ValidCreate(startDate: new DateOnly(2026, 3, 10), endDate: new DateOnly(2026, 3, 9)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.RecurringTransactions.EndDateBeforeStart);
    }

    [Fact]
    public void Update_WhenIdIsMissing_ReturnsIdRequired()
    {
        var command = new UpdateRecurringTransactionCommand(
            Guid.Empty,
            TransactionType.Expense,
            "Rent",
            100m,
            null,
            Guid.CreateVersion7(),
            null,
            null,
            RecurringFrequency.Monthly,
            1,
            new DateOnly(2026, 3, 1),
            null,
            1);

        var result = _updateValidator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == ErrorCodes.RecurringTransactions.IdRequired);
    }

    [Fact]
    public void Update_WhenValid_ReturnsValid()
    {
        var command = new UpdateRecurringTransactionCommand(
            Guid.CreateVersion7(),
            TransactionType.Income,
            "Salary",
            1000m,
            null,
            Guid.CreateVersion7(),
            null,
            null,
            RecurringFrequency.Yearly,
            1,
            new DateOnly(2026, 3, 1),
            new DateOnly(2028, 3, 1),
            1);

        Assert.True(_updateValidator.Validate(command).IsValid);
    }
}
