using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Domain.Transactions;

namespace Clovance.UnitTests.Domain.RecurringTransactions;

public class RecurringTransactionTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly AccountId FromAccountId = AccountId.New();
    private static readonly AccountId ToAccountId = AccountId.New();

    [Fact]
    public void Create_WithFutureStart_IsActiveAndDoesNotBackfill()
    {
        var today = new DateOnly(2026, 3, 10);
        var start = new DateOnly(2026, 3, 20);

        var rule = Create(RecurringFrequency.Daily, startDate: start, today: today);

        Assert.Equal(RecurringTransactionStatus.Active, rule.Status);
        Assert.Equal(start, rule.NextOccurrenceDate);
        Assert.Null(rule.LastGeneratedDate);
    }

    [Fact]
    public void Create_WithPastStart_StartsAtFirstOccurrenceOnOrAfterToday()
    {
        var rule = Create(
            RecurringFrequency.Monthly,
            startDate: new DateOnly(2026, 1, 31),
            today: new DateOnly(2026, 2, 15));

        Assert.Equal(new DateOnly(2026, 2, 28), rule.NextOccurrenceDate);
        Assert.Null(rule.LastGeneratedDate);
    }

    [Fact]
    public void Create_WhenRangeAlreadyEnded_IsCompletedWithoutNextDate()
    {
        var rule = Create(
            RecurringFrequency.Daily,
            startDate: new DateOnly(2026, 1, 1),
            endDate: new DateOnly(2026, 1, 5),
            today: new DateOnly(2026, 2, 1));

        Assert.Equal(RecurringTransactionStatus.Completed, rule.Status);
        Assert.Null(rule.NextOccurrenceDate);
    }

    [Fact]
    public void RecordGeneration_AdvancesAndCompletesAtEndDate()
    {
        var rule = Create(
            RecurringFrequency.Daily,
            startDate: new DateOnly(2026, 3, 10),
            endDate: new DateOnly(2026, 3, 11),
            today: new DateOnly(2026, 3, 10));

        rule.RecordGeneration(new DateOnly(2026, 3, 10), UserId);
        Assert.Equal(new DateOnly(2026, 3, 10), rule.LastGeneratedDate);
        Assert.Equal(new DateOnly(2026, 3, 11), rule.NextOccurrenceDate);
        Assert.Equal(RecurringTransactionStatus.Active, rule.Status);

        rule.RecordGeneration(new DateOnly(2026, 3, 11), UserId);
        Assert.Equal(new DateOnly(2026, 3, 11), rule.LastGeneratedDate);
        Assert.Null(rule.NextOccurrenceDate);
        Assert.Equal(RecurringTransactionStatus.Completed, rule.Status);
    }

    [Fact]
    public void PauseAndResume_SkipPausedOccurrences()
    {
        var rule = Create(
            RecurringFrequency.Daily,
            startDate: new DateOnly(2026, 3, 1),
            today: new DateOnly(2026, 3, 1));

        rule.RecordGeneration(new DateOnly(2026, 3, 1), UserId);
        rule.Pause(UserId);

        Assert.Equal(RecurringTransactionStatus.Paused, rule.Status);
        Assert.Equal(new DateOnly(2026, 3, 2), rule.NextOccurrenceDate);

        rule.Resume(new DateOnly(2026, 3, 10), UserId);

        Assert.Equal(RecurringTransactionStatus.Active, rule.Status);
        Assert.Equal(new DateOnly(2026, 3, 10), rule.NextOccurrenceDate);
        Assert.Equal(new DateOnly(2026, 3, 1), rule.LastGeneratedDate);
    }

    [Fact]
    public void Resume_AfterEndDate_CompletesRule()
    {
        var rule = Create(
            RecurringFrequency.Daily,
            startDate: new DateOnly(2026, 3, 1),
            endDate: new DateOnly(2026, 3, 5),
            today: new DateOnly(2026, 3, 1));
        rule.Pause(UserId);

        rule.Resume(new DateOnly(2026, 3, 10), UserId);

        Assert.Equal(RecurringTransactionStatus.Completed, rule.Status);
        Assert.Null(rule.NextOccurrenceDate);
    }

    [Fact]
    public void Update_DoesNotRegenerateAfterLastGeneratedDateAndClearsAttention()
    {
        var rule = Create(
            RecurringFrequency.Daily,
            startDate: new DateOnly(2026, 3, 1),
            today: new DateOnly(2026, 3, 1));

        for (var day = 1; day <= 5; day++)
        {
            rule.RecordGeneration(new DateOnly(2026, 3, day), UserId);
        }

        rule.MarkNeedsAttention("categories.archived", UserId);

        rule.Update(
            rule.Type,
            rule.Description,
            rule.Amount,
            rule.PrincipalAmount,
            rule.AccountId,
            rule.ToAccountId,
            rule.CategoryId,
            RecurringFrequency.Daily,
            2,
            new DateOnly(2026, 3, 1),
            null,
            new DateOnly(2026, 3, 10),
            UserId);

        Assert.Equal(RecurringTransactionStatus.Active, rule.Status);
        Assert.Null(rule.LastErrorCode);
        Assert.Equal(new DateOnly(2026, 3, 11), rule.NextOccurrenceDate);
    }

    [Fact]
    public void Update_PausedRuleStaysPaused()
    {
        var rule = Create(
            RecurringFrequency.Daily,
            startDate: new DateOnly(2026, 3, 1),
            today: new DateOnly(2026, 3, 1));
        rule.Pause(UserId);

        rule.Update(
            rule.Type,
            rule.Description,
            rule.Amount,
            rule.PrincipalAmount,
            rule.AccountId,
            rule.ToAccountId,
            rule.CategoryId,
            RecurringFrequency.Daily,
            1,
            new DateOnly(2026, 3, 1),
            null,
            new DateOnly(2026, 3, 10),
            UserId);

        Assert.Equal(RecurringTransactionStatus.Paused, rule.Status);
        Assert.Equal(new DateOnly(2026, 3, 10), rule.NextOccurrenceDate);
    }

    [Fact]
    public void MarkNeedsAttention_SetsStatusAndErrorCode()
    {
        var rule = Create(
            RecurringFrequency.Daily,
            startDate: new DateOnly(2026, 3, 10),
            today: new DateOnly(2026, 3, 10));

        rule.MarkNeedsAttention("accounts.account.not_found", UserId);

        Assert.Equal(RecurringTransactionStatus.NeedsAttention, rule.Status);
        Assert.Equal("accounts.account.not_found", rule.LastErrorCode);
        Assert.Equal(new DateOnly(2026, 3, 10), rule.NextOccurrenceDate);
    }

    [Theory]
    [InlineData(TransactionType.OpeningBalance)]
    public void Create_WithUnsupportedType_Throws(TransactionType type)
    {
        Assert.Throws<InvalidOperationException>(() =>
            RecurringTransaction.Create(
                type,
                TransactionDescription.Create("Opening"),
                TransactionAmount.Create(10m),
                TransactionPrincipalAmount.Create(null),
                FromAccountId,
                null,
                null,
                RecurringFrequency.Daily,
                1,
                new DateOnly(2026, 3, 10),
                null,
                new DateOnly(2026, 3, 10),
                UserId));
    }

    [Fact]
    public void Create_TransferWithCategory_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            RecurringTransaction.Create(
                TransactionType.Transfer,
                TransactionDescription.Create("Move"),
                TransactionAmount.Create(10m),
                TransactionPrincipalAmount.Create(null),
                FromAccountId,
                ToAccountId,
                CategoryId.New(),
                RecurringFrequency.Daily,
                1,
                new DateOnly(2026, 3, 10),
                null,
                new DateOnly(2026, 3, 10),
                UserId));
    }

    [Fact]
    public void Pause_CompletedRule_Throws()
    {
        var rule = Create(
            RecurringFrequency.Daily,
            startDate: new DateOnly(2026, 1, 1),
            endDate: new DateOnly(2026, 1, 2),
            today: new DateOnly(2026, 3, 10));

        Assert.Throws<InvalidOperationException>(() => rule.Pause(UserId));
    }

    private static RecurringTransaction Create(
        RecurringFrequency frequency,
        DateOnly startDate,
        DateOnly today,
        DateOnly? endDate = null)
    {
        return RecurringTransaction.Create(
            TransactionType.Expense,
            TransactionDescription.Create("Utilities"),
            TransactionAmount.Create(45m),
            TransactionPrincipalAmount.Create(null),
            FromAccountId,
            null,
            null,
            frequency,
            1,
            startDate,
            endDate,
            today,
            UserId);
    }
}
