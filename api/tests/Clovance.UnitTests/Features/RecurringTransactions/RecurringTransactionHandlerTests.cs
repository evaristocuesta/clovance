using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.RecurringTransactions;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.RecurringTransactions.CreateRecurringTransaction;
using Clovance.ApiService.Features.RecurringTransactions.DeleteRecurringTransaction;
using Clovance.ApiService.Features.RecurringTransactions.GetRecurringTransactionById;
using Clovance.ApiService.Features.RecurringTransactions.GetRecurringTransactions;
using Clovance.ApiService.Features.RecurringTransactions.PauseRecurringTransaction;
using Clovance.ApiService.Features.RecurringTransactions.ResumeRecurringTransaction;
using Clovance.ApiService.Features.RecurringTransactions.UpdateRecurringTransaction;
using Clovance.ApiService.Infrastructure.Database;
using Clovance.ApiService.Infrastructure.RecurringTransactions;
using Clovance.ApiService.Shared;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Clovance.UnitTests.Features.RecurringTransactions;

public class RecurringTransactionHandlerTests : FeatureTestBase
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;
    private readonly IRecurringTransactionProcessor _processor;
    private readonly MutableTimeProvider _timeProvider;
    private readonly RecurringTransactionClock _clock;
    private readonly Guid _userId = Guid.CreateVersion7();
    private readonly DateOnly _today = new(2026, 3, 10);

    private readonly Account _checking;
    private readonly Account _savings;
    private readonly Account _loan;
    private readonly Category _expenseCategory;

    public RecurringTransactionHandlerTests()
    {
        _context = TestDbContextFactory.CreateInMemoryDbContext();
        _contextAccessor = Substitute.For<IHttpContextAccessor>();
        _processor = Substitute.For<IRecurringTransactionProcessor>();
        _timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.Zero));
        _clock = new RecurringTransactionClock(
            _timeProvider,
            Options.Create(new RecurringTransactionsOptions { TimeZone = "UTC" }));

        _checking = Account.Create("Checking", AccountType.Checking, "EUR", _userId);
        _savings = Account.Create("Savings", AccountType.Savings, "EUR", _userId);
        _loan = Account.Create("Loan", AccountType.Loan, "EUR", _userId);
        _expenseCategory = Category.Create(
            CategoryName.Create("Rent"),
            CategoryType.Expense,
            parent: null,
            color: null,
            sortOrder: 0,
            _userId);

        _context.Accounts.AddRange(_checking, _savings, _loan);
        _context.Categories.Add(_expenseCategory);
        _context.SaveChanges();
    }

    [Fact]
    public async Task Create_WhenExpenseIsDueToday_PersistsRuleAndInvokesProcessor()
    {
        Authenticate(_contextAccessor, _userId);
        var handler = CreateHandler();

        var result = await handler.HandleAsync(
            CreateCommand(
                type: TransactionType.Expense,
                amount: 50m,
                accountId: _checking.Id.Value,
                categoryId: _expenseCategory.Id.Value,
                startDate: _today),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var dto = result.Value.RecurringTransaction;
        Assert.Equal(50m, dto.Amount);
        Assert.Equal(RecurringTransactionStatus.Active, dto.Status);
        Assert.Equal(_today, dto.NextOccurrenceDate);
        Assert.Equal(_expenseCategory.Id.Value, dto.CategoryId);
        Assert.Equal(_userId, (await _context.RecurringTransactions.SingleAsync(TestContext.Current.CancellationToken)).CreatedBy);
        await _processor.Received(1).ProcessRuleNowAsync(dto.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WhenTransferStartsInFuture_PersistsBothAccountsAndStartDate()
    {
        Authenticate(_contextAccessor, _userId);
        var handler = CreateHandler();
        var start = _today.AddDays(7);

        var result = await handler.HandleAsync(
            CreateCommand(
                type: TransactionType.Transfer,
                amount: 75m,
                accountId: _checking.Id.Value,
                toAccountId: _savings.Id.Value,
                startDate: start),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(_savings.Id.Value, result.Value.RecurringTransaction.ToAccountId);
        Assert.Equal(start, result.Value.RecurringTransaction.NextOccurrenceDate);
    }

    [Fact]
    public async Task Create_WhenExpenseAccountIsNotEligible_ReturnsInvalidAccount()
    {
        Authenticate(_contextAccessor, _userId);
        var handler = CreateHandler();

        var result = await handler.HandleAsync(
            CreateCommand(accountId: _loan.Id.Value, startDate: _today),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Accounts.AccountTypeInvalid, result.Error?.Code);
        Assert.Empty(_context.RecurringTransactions);
        await _processor.DidNotReceive().ProcessRuleNowAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WhenCategoryIsArchived_ReturnsArchivedAndPersistsNothing()
    {
        Authenticate(_contextAccessor, _userId);
        _expenseCategory.Archive(_userId, hasActiveChildren: false);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = CreateHandler();

        var result = await handler.HandleAsync(
            CreateCommand(
                accountId: _checking.Id.Value,
                categoryId: _expenseCategory.Id.Value,
                startDate: _today),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryArchived, result.Error?.Code);
        Assert.Empty(_context.RecurringTransactions);
    }

    [Fact]
    public async Task Create_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(
            CreateCommand(accountId: _checking.Id.Value, startDate: _today),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Auth.UserNotAuthenticated, result.Error?.Code);
    }

    [Fact]
    public async Task Create_WhenLoanPaymentHasCreditCardDestinationAndCategory_ReturnsNotAllowed()
    {
        Authenticate(_contextAccessor, _userId);
        var creditCard = Account.Create("Card", AccountType.CreditCard, "EUR", _userId);
        _context.Accounts.Add(creditCard);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = CreateHandler();

        var result = await handler.HandleAsync(
            CreateCommand(
                type: TransactionType.LoanPayment,
                amount: 100m,
                principalAmount: 40m,
                accountId: _checking.Id.Value,
                toAccountId: creditCard.Id.Value,
                categoryId: _expenseCategory.Id.Value,
                startDate: _today),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.Categories.CategoryNotAllowedForCreditCardPayment, result.Error?.Code);
    }

    [Fact]
    public async Task Update_ChangesTemplateAndInvokesProcessor()
    {
        Authenticate(_contextAccessor, _userId);
        var rule = RecurringTransaction.Create(
            TransactionType.Expense,
            TransactionDescription.Create("Old rent"),
            TransactionAmount.Create(50m),
            TransactionPrincipalAmount.Create(null),
            _checking.Id,
            null,
            _expenseCategory.Id,
            RecurringFrequency.Monthly,
            1,
            _today,
            null,
            _today.AddDays(-5),
            _userId);
        _context.RecurringTransactions.Add(rule);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new UpdateRecurringTransactionCommandHandler(
            _context,
            _contextAccessor,
            _clock,
            _processor);

        var command = new UpdateRecurringTransactionCommand(
            rule.Id.Value,
            TransactionType.Expense,
            "New rent",
            80m,
            null,
            _checking.Id.Value,
            null,
            _expenseCategory.Id.Value,
            RecurringFrequency.Monthly,
            2,
            _today,
            null,
            0);

        var result = await handler.HandleAsync(command, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("New rent", result.Value.RecurringTransaction.Description);
        Assert.Equal(80m, result.Value.RecurringTransaction.Amount);
        Assert.Equal(2, result.Value.RecurringTransaction.Interval);
        Assert.Equal(_today, result.Value.RecurringTransaction.NextOccurrenceDate);
        await _processor.Received(1).ProcessRuleNowAsync(rule.Id.Value, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_WhenRuleDoesNotExist_ReturnsNotFound()
    {
        Authenticate(_contextAccessor, _userId);
        var handler = new UpdateRecurringTransactionCommandHandler(
            _context,
            _contextAccessor,
            _clock,
            _processor);

        var result = await handler.HandleAsync(
            new UpdateRecurringTransactionCommand(
                Guid.CreateVersion7(),
                TransactionType.Expense,
                "Rent",
                50m,
                null,
                _checking.Id.Value,
                null,
                null,
                RecurringFrequency.Monthly,
                1,
                _today,
                null,
                0),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.RecurringTransactions.NotFound, result.Error?.Code);
    }

    [Fact]
    public async Task Pause_AndResume_ChangeStatusAndResumeInvokesProcessor()
    {
        Authenticate(_contextAccessor, _userId);
        var rule = CreateRule(startDate: _today);
        var pauseHandler = new PauseRecurringTransactionCommandHandler(_context, _contextAccessor);

        var paused = await pauseHandler.HandleAsync(
            new PauseRecurringTransactionCommand(rule.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(paused.IsSuccess);
        Assert.Equal(RecurringTransactionStatus.Paused, paused.Value.RecurringTransaction.Status);

        _timeProvider.UtcNow = new DateTimeOffset(2026, 3, 15, 12, 0, 0, TimeSpan.Zero);
        var resumeHandler = new ResumeRecurringTransactionCommandHandler(
            _context,
            _contextAccessor,
            _clock,
            _processor);

        var resumed = await resumeHandler.HandleAsync(
            new ResumeRecurringTransactionCommand(rule.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(resumed.IsSuccess);
        Assert.Equal(RecurringTransactionStatus.Active, resumed.Value.RecurringTransaction.Status);
        Assert.Equal(new DateOnly(2026, 3, 15), resumed.Value.RecurringTransaction.NextOccurrenceDate);
        await _processor.Received(1).ProcessRuleNowAsync(rule.Id.Value, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_RemovesRule_AndGetByIdThenReturnsNotFound()
    {
        Authenticate(_contextAccessor, _userId);
        var rule = CreateRule(startDate: _today);
        var deleteHandler = new DeleteRecurringTransactionCommandHandler(_context);

        var deleted = await deleteHandler.HandleAsync(
            new DeleteRecurringTransactionCommand(rule.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(deleted.IsSuccess);
        Assert.Empty(_context.RecurringTransactions);

        var getHandler = new GetRecurringTransactionByIdQueryHandler(_context);
        var getResult = await getHandler.HandleAsync(
            new GetRecurringTransactionByIdQuery(rule.Id.Value),
            TestContext.Current.CancellationToken);

        Assert.True(getResult.IsFailure);
        Assert.Equal(ErrorCodes.RecurringTransactions.NotFound, getResult.Error?.Code);
    }

    [Fact]
    public async Task GetList_ReturnsRulesWithNullNextDateLast()
    {
        var active = CreateRule(startDate: _today, description: "Active");
        CreateRule(
            startDate: new DateOnly(2026, 1, 1),
            endDate: new DateOnly(2026, 1, 2),
            todayOverride: _today,
            description: "Completed");

        var handler = new GetRecurringTransactionsQueryHandler(_context);
        var result = await handler.HandleAsync(
            new GetRecurringTransactionsQuery(),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.RecurringTransactions.Count);
        Assert.Equal(active.Id.Value, result.Value.RecurringTransactions[0].Id);
        Assert.Equal(RecurringTransactionStatus.Completed, result.Value.RecurringTransactions[1].Status);
    }

    private CreateRecurringTransactionCommandHandler CreateHandler() =>
        new(_context, _contextAccessor, _clock, _processor);

    private static CreateRecurringTransactionCommand CreateCommand(
        TransactionType type = TransactionType.Expense,
        decimal amount = 50m,
        decimal? principalAmount = null,
        Guid? accountId = null,
        Guid? toAccountId = null,
        Guid? categoryId = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        RecurringFrequency frequency = RecurringFrequency.Daily,
        int interval = 1) =>
        new(
            type,
            "Rent",
            amount,
            principalAmount,
            accountId ?? Guid.Empty,
            toAccountId,
            categoryId,
            frequency,
            interval,
            startDate ?? new DateOnly(2026, 3, 10),
            endDate);

    private RecurringTransaction CreateRule(
        DateOnly startDate,
        DateOnly? endDate = null,
        DateOnly? todayOverride = null,
        string description = "Rent")
    {
        var rule = RecurringTransaction.Create(
            TransactionType.Expense,
            TransactionDescription.Create(description),
            TransactionAmount.Create(50m),
            TransactionPrincipalAmount.Create(null),
            _checking.Id,
            null,
            _expenseCategory.Id,
            RecurringFrequency.Daily,
            1,
            startDate,
            endDate,
            todayOverride ?? _today,
            _userId);

        _context.RecurringTransactions.Add(rule);
        _context.SaveChanges();
        return rule;
    }

    private sealed class MutableTimeProvider : TimeProvider
    {
        public MutableTimeProvider(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; set; }

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
