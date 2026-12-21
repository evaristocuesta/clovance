using System.Net.Http.Json;
using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Accounts;
using Clovance.ApiService.Features.Categories;
using Clovance.ApiService.Infrastructure.Database;
using Clovance.ApiService.Infrastructure.RecurringTransactions;
using Clovance.ApiService.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Clovance.IntegrationTests.Features.RecurringTransactions;

public class RecurringTransactionsProcessorTests : RecurringTransactionIntegrationTestBase
{
    private static readonly Guid RuleCreatorId = Guid.CreateVersion7();

    public RecurringTransactionsProcessorTests(AspireFixture fixture) : base(fixture)
    {
    }

    [Fact]
    public async Task ProcessRuleNow_GeneratesEveryTypeExactlyOnce()
    {
        var setup = await CreateSetupAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var today = new DateOnly(2020, 6, 15);

        var incomeRule = NewRule(
            TransactionType.Income,
            amount: 1000m,
            setup.Checking,
            toAccount: null,
            category: setup.IncomeCategory,
            description: $"income-{marker}",
            startDate: today,
            createdToday: today);
        var expenseRule = NewRule(
            TransactionType.Expense,
            amount: 50m,
            setup.Checking,
            toAccount: null,
            category: setup.ExpenseCategory,
            description: $"expense-{marker}",
            startDate: today,
            createdToday: today);
        var transferRule = NewRule(
            TransactionType.Transfer,
            amount: 200m,
            setup.Checking,
            toAccount: setup.Savings,
            category: null,
            description: $"transfer-{marker}",
            startDate: today,
            createdToday: today);
        var loanRule = NewRule(
            TransactionType.LoanPayment,
            amount: 300m,
            setup.Checking,
            toAccount: setup.Loan,
            category: setup.ExpenseCategory,
            description: $"loan-{marker}",
            startDate: today,
            createdToday: today,
            principalAmount: 120m);

        var rules = new[] { incomeRule, expenseRule, transferRule, loanRule };
        foreach (var rule in rules)
        {
            await AddRuleAsync(rule);
        }

        var processor = CreateProcessor(today);

        foreach (var rule in rules)
        {
            await processor.ProcessRuleNowAsync(rule.Id.Value, TestContext.Current.CancellationToken);
        }

        foreach (var rule in rules)
        {
            await processor.ProcessRuleNowAsync(rule.Id.Value, TestContext.Current.CancellationToken);
        }

        var transactions = await GetTransactionsByDescriptionAsync(marker);
        Assert.Equal(6, transactions.Count);

        var income = Assert.Single(transactions, t => t.Description.Value == $"income-{marker}");
        Assert.Equal(TransactionType.Income, income.Type);
        Assert.Equal(1000m, income.Amount.Value);
        Assert.Equal(setup.Checking.Id, income.AccountId.Value);
        Assert.Equal(setup.IncomeCategory.Id, income.CategoryId?.Value);

        var expense = Assert.Single(transactions, t => t.Description.Value == $"expense-{marker}");
        Assert.Equal(TransactionType.Expense, expense.Type);
        Assert.Equal(-50m, expense.Amount.Value);
        Assert.Equal(setup.ExpenseCategory.Id, expense.CategoryId?.Value);

        var transferRows = transactions
            .Where(t => t.Description.Value == $"transfer-{marker}")
            .OrderBy(t => t.Amount.Value)
            .ToList();
        Assert.Equal(2, transferRows.Count);
        Assert.Equal(-200m, transferRows[0].Amount.Value);
        Assert.Equal(200m, transferRows[1].Amount.Value);
        Assert.Equal(setup.Checking.Id, transferRows[0].AccountId.Value);
        Assert.Equal(setup.Savings.Id, transferRows[1].AccountId.Value);
        Assert.Equal(transferRows[1].Id, transferRows[0].RelatedTransactionId);
        Assert.Equal(transferRows[0].Id, transferRows[1].RelatedTransactionId);

        var loanRows = transactions
            .Where(t => t.Description.Value == $"loan-{marker}")
            .OrderBy(t => t.Amount.Value)
            .ToList();
        Assert.Equal(2, loanRows.Count);
        Assert.Equal(-300m, loanRows[0].Amount.Value);
        Assert.Equal(-120m, loanRows[0].PrincipalAmount?.Value);
        Assert.Equal(120m, loanRows[1].Amount.Value);
        Assert.Null(loanRows[1].PrincipalAmount?.Value);
        Assert.Equal(setup.Checking.Id, loanRows[0].AccountId.Value);
        Assert.Equal(setup.Loan.Id, loanRows[1].AccountId.Value);
        Assert.Equal(setup.ExpenseCategory.Id, loanRows[0].CategoryId?.Value);
        Assert.Equal(setup.ExpenseCategory.Id, loanRows[1].CategoryId?.Value);
        Assert.Equal(loanRows[1].Id, loanRows[0].RelatedTransactionId);
        Assert.Equal(loanRows[0].Id, loanRows[1].RelatedTransactionId);

        foreach (var rule in rules)
        {
            var saved = await GetRuleAsync(rule.Id.Value);
            Assert.Equal(today, saved.LastGeneratedDate);
            Assert.Equal(today.AddDays(1), saved.NextOccurrenceDate);
            Assert.Equal(RecurringTransactionStatus.Active, saved.Status);
            Assert.Null(saved.LastErrorCode);
        }
    }

    [Fact]
    public async Task ProcessRuleNow_CatchesUpMissedOccurrencesAfterDowntime()
    {
        var setup = await CreateSetupAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var start = new DateOnly(2020, 6, 10);
        var today = new DateOnly(2020, 6, 13);

        var rule = NewRule(
            TransactionType.Expense,
            amount: 10m,
            setup.Checking,
            toAccount: null,
            category: null,
            description: $"catchup-{marker}",
            startDate: start,
            createdToday: start);
        await AddRuleAsync(rule);

        var processor = CreateProcessor(today);
        await processor.ProcessRuleNowAsync(rule.Id.Value, TestContext.Current.CancellationToken);

        var transactions = await GetTransactionsByDescriptionAsync(marker);
        Assert.Equal(4, transactions.Count);
        Assert.Equal(
            new[] { new DateOnly(2020, 6, 10), new DateOnly(2020, 6, 11), new DateOnly(2020, 6, 12), new DateOnly(2020, 6, 13) },
            transactions.Select(t => t.Date.Value).OrderBy(d => d).ToArray());

        await processor.ProcessRuleNowAsync(rule.Id.Value, TestContext.Current.CancellationToken);
        Assert.Equal(4, (await GetTransactionsByDescriptionAsync(marker)).Count);

        var saved = await GetRuleAsync(rule.Id.Value);
        Assert.Equal(today, saved.LastGeneratedDate);
        Assert.Equal(today.AddDays(1), saved.NextOccurrenceDate);
        Assert.Equal(RecurringTransactionStatus.Active, saved.Status);
    }

    [Fact]
    public async Task ProcessRuleNow_StopsAtEndDateAndCompletesRule()
    {
        var setup = await CreateSetupAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var start = new DateOnly(2020, 6, 10);
        var end = new DateOnly(2020, 6, 11);

        var rule = NewRule(
            TransactionType.Expense,
            amount: 10m,
            setup.Checking,
            toAccount: null,
            category: null,
            description: $"ended-{marker}",
            startDate: start,
            createdToday: start,
            endDate: end);
        await AddRuleAsync(rule);

        var processor = CreateProcessor(new DateOnly(2020, 6, 20));
        await processor.ProcessRuleNowAsync(rule.Id.Value, TestContext.Current.CancellationToken);
        await processor.ProcessRuleNowAsync(rule.Id.Value, TestContext.Current.CancellationToken);

        var transactions = await GetTransactionsByDescriptionAsync(marker);
        Assert.Equal(2, transactions.Count);
        Assert.All(transactions, transaction => Assert.Equal(-10m, transaction.Amount.Value));

        var saved = await GetRuleAsync(rule.Id.Value);
        Assert.Equal(RecurringTransactionStatus.Completed, saved.Status);
        Assert.Null(saved.NextOccurrenceDate);
        Assert.Equal(end, saved.LastGeneratedDate);
    }

    [Fact]
    public async Task PausedRule_DoesNotGenerateAndResumeSkipsThePausedPeriod()
    {
        var setup = await CreateSetupAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var start = new DateOnly(2020, 6, 10);
        var resumeDay = new DateOnly(2020, 6, 13);

        var rule = NewRule(
            TransactionType.Expense,
            amount: 10m,
            setup.Checking,
            toAccount: null,
            category: null,
            description: $"paused-{marker}",
            startDate: start,
            createdToday: start);
        rule.Pause(RuleCreatorId);
        await AddRuleAsync(rule);

        var processor = CreateProcessor(resumeDay);
        await processor.ProcessRuleNowAsync(rule.Id.Value, TestContext.Current.CancellationToken);

        Assert.Empty(await GetTransactionsByDescriptionAsync(marker));
        var paused = await GetRuleAsync(rule.Id.Value);
        Assert.Equal(RecurringTransactionStatus.Paused, paused.Status);
        Assert.Equal(start, paused.NextOccurrenceDate);

        await WithDbAsync(async dbContext =>
        {
            var tracked = await dbContext.RecurringTransactions
                .FirstAsync(r => r.Id == rule.Id, TestContext.Current.CancellationToken);
            tracked.Resume(resumeDay, RuleCreatorId);
            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        });

        await processor.ProcessRuleNowAsync(rule.Id.Value, TestContext.Current.CancellationToken);

        var transactions = await GetTransactionsByDescriptionAsync(marker);
        var generated = Assert.Single(transactions);
        Assert.Equal(resumeDay, generated.Date.Value);

        var resumed = await GetRuleAsync(rule.Id.Value);
        Assert.Equal(RecurringTransactionStatus.Active, resumed.Status);
        Assert.Equal(resumeDay, resumed.LastGeneratedDate);
        Assert.Equal(resumeDay.AddDays(1), resumed.NextOccurrenceDate);
    }

    [Fact]
    public async Task ProcessRuleNow_WhenAccountWasDeleted_MarksNeedsAttentionAndCanRecoverAfterUpdate()
    {
        var setup = await CreateSetupAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var today = new DateOnly(2020, 6, 15);

        var rule = NewRule(
            TransactionType.Expense,
            amount: 10m,
            setup.Checking,
            toAccount: null,
            category: null,
            description: $"deleted-account-{marker}",
            startDate: today,
            createdToday: today);
        await AddRuleAsync(rule);

        var deleteAccount = await Client.DeleteAsync(
            $"/api/accounts/{setup.Checking.Id}",
            TestContext.Current.CancellationToken);
        deleteAccount.EnsureSuccessStatusCode();

        var processor = CreateProcessor(today);
        await processor.ProcessRuleNowAsync(rule.Id.Value, TestContext.Current.CancellationToken);

        Assert.Empty(await GetTransactionsByDescriptionAsync(marker));
        var failed = await GetRuleAsync(rule.Id.Value);
        Assert.Equal(RecurringTransactionStatus.NeedsAttention, failed.Status);
        Assert.Equal(ErrorCodes.Accounts.AccountTypeInvalid, failed.LastErrorCode);
        Assert.Null(failed.LastGeneratedDate);
        Assert.Equal(today, failed.NextOccurrenceDate);

        var restoreAccount = await Client.PutAsJsonAsync(
            $"/api/accounts/{setup.Checking.Id}/restore",
            new { },
            TestContext.Current.CancellationToken);
        restoreAccount.EnsureSuccessStatusCode();

        await WithDbAsync(async dbContext =>
        {
            var tracked = await dbContext.RecurringTransactions
                .FirstAsync(r => r.Id == rule.Id, TestContext.Current.CancellationToken);
            tracked.Update(
                tracked.Type,
                tracked.Description,
                tracked.Amount,
                tracked.PrincipalAmount,
                tracked.AccountId,
                tracked.ToAccountId,
                tracked.CategoryId,
                tracked.Frequency,
                tracked.Interval,
                tracked.StartDate,
                tracked.EndDate,
                today,
                RuleCreatorId);
            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        });

        await processor.ProcessRuleNowAsync(rule.Id.Value, TestContext.Current.CancellationToken);

        Assert.Single(await GetTransactionsByDescriptionAsync(marker));
        var recovered = await GetRuleAsync(rule.Id.Value);
        Assert.Equal(RecurringTransactionStatus.Active, recovered.Status);
        Assert.Null(recovered.LastErrorCode);
        Assert.Equal(today, recovered.LastGeneratedDate);
    }

    [Fact]
    public async Task ProcessRuleNow_WhenInvokedConcurrently_GeneratesNoDuplicates()
    {
        var setup = await CreateSetupAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var today = new DateOnly(2020, 6, 15);

        var rule = NewRule(
            TransactionType.Expense,
            amount: 10m,
            setup.Checking,
            toAccount: null,
            category: null,
            description: $"concurrent-{marker}",
            startDate: today,
            createdToday: today);
        await AddRuleAsync(rule);

        var processor = CreateProcessor(today);

        var runs = Enumerable.Range(0, 4)
            .Select(_ => processor.ProcessRuleNowAsync(rule.Id.Value, TestContext.Current.CancellationToken))
            .ToArray();

        await Task.WhenAll(runs);

        Assert.Single(await GetTransactionsByDescriptionAsync(marker));
        var saved = await GetRuleAsync(rule.Id.Value);
        Assert.Equal(today, saved.LastGeneratedDate);
        Assert.Equal(today.AddDays(1), saved.NextOccurrenceDate);
    }

    [Fact]
    public async Task ProcessDue_GeneratesOnlyRulesWhoseDateHasArrived()
    {
        var setup = await CreateSetupAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var today = new DateOnly(2019, 1, 10);
        var future = new DateOnly(2019, 1, 20);

        var dueRule = NewRule(
            TransactionType.Expense,
            amount: 10m,
            setup.Checking,
            toAccount: null,
            category: null,
            description: $"due-{marker}",
            startDate: today,
            createdToday: today);
        var futureRule = NewRule(
            TransactionType.Expense,
            amount: 10m,
            setup.Checking,
            toAccount: null,
            category: null,
            description: $"future-{marker}",
            startDate: future,
            createdToday: today);

        await AddRuleAsync(dueRule);
        await AddRuleAsync(futureRule);

        var processor = CreateProcessor(today);
        await processor.ProcessDueAsync(TestContext.Current.CancellationToken);

        var dueTransactions = await GetTransactionsByDescriptionAsync($"due-{marker}");
        Assert.Single(dueTransactions);
        Assert.Equal(today, dueTransactions[0].Date.Value);
        Assert.Empty(await GetTransactionsByDescriptionAsync($"future-{marker}"));

        var savedDue = await GetRuleAsync(dueRule.Id.Value);
        var savedFuture = await GetRuleAsync(futureRule.Id.Value);
        Assert.Equal(today.AddDays(1), savedDue.NextOccurrenceDate);
        Assert.Equal(future, savedFuture.NextOccurrenceDate);
        Assert.Null(savedFuture.LastGeneratedDate);
    }

    private async Task<TestSetup> CreateSetupAsync()
    {
        await AuthenticateAdminAsync();
        var checking = await CreateAssetAccountAsync();
        var savings = await CreateSecondAssetAccountAsync();
        var loan = await CreateLiabilityAccountAsync();
        var expenseCategory = await CreateRecurringCategoryAsync(CategoryType.Expense);
        var incomeCategory = await CreateRecurringCategoryAsync(CategoryType.Income);

        return new TestSetup(checking, savings, loan, expenseCategory, incomeCategory);
    }

    private static RecurringTransaction NewRule(
        TransactionType type,
        decimal amount,
        AccountDto account,
        AccountDto? toAccount,
        CategoryDto? category,
        string description,
        DateOnly startDate,
        DateOnly createdToday,
        DateOnly? endDate = null,
        decimal? principalAmount = null) =>
        RecurringTransaction.Create(
            type,
            TransactionDescription.Create(description),
            TransactionAmount.Create(amount),
            TransactionPrincipalAmount.Create(principalAmount),
            AccountId.Create(account.Id),
            toAccount is null ? null : AccountId.Create(toAccount.Id),
            category is null ? null : CategoryId.Create(category.Id),
            RecurringFrequency.Daily,
            1,
            startDate,
            endDate,
            createdToday,
            RuleCreatorId);

    private async Task AddRuleAsync(RecurringTransaction rule)
    {
        await WithDbAsync(async dbContext =>
        {
            dbContext.RecurringTransactions.Add(rule);
            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        });
    }

    private async Task<RecurringTransaction> GetRuleAsync(Guid id)
    {
        return await WithDbAsync(async dbContext =>
            await dbContext.RecurringTransactions
                .AsNoTracking()
                .FirstAsync(r => r.Id == RecurringTransactionId.Create(id), TestContext.Current.CancellationToken));
    }

    private async Task WithDbAsync(Func<ClovanceDbContext, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ClovanceDbContext>();
        await action(dbContext);
    }

    private async Task<T> WithDbAsync<T>(Func<ClovanceDbContext, Task<T>> action)
    {
        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ClovanceDbContext>();
        return await action(dbContext);
    }

    private RecurringTransactionProcessor CreateProcessor(DateOnly today)
    {
        var factory = Services.GetRequiredService<IDbContextFactory<ClovanceDbContext>>();
        var options = Options.Create(new RecurringTransactionsOptions
        {
            TimeZone = "UTC",
            MaxOccurrencesPerRulePerRun = 500
        });
        var clock = new RecurringTransactionClock(new FixedTimeProvider(today), options);

        return new RecurringTransactionProcessor(
            factory,
            options,
            clock,
            NullLogger<RecurringTransactionProcessor>.Instance);
    }

    private sealed record TestSetup(
        AccountDto Checking,
        AccountDto Savings,
        AccountDto Loan,
        CategoryDto ExpenseCategory,
        CategoryDto IncomeCategory);

    private sealed class FixedTimeProvider : TimeProvider
    {
        public FixedTimeProvider(DateOnly date)
        {
            UtcNow = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        }

        public DateTimeOffset UtcNow { get; }

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
