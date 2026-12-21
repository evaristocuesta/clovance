using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Transactions;

internal sealed record CreatedTransaction(Transaction Transaction, Category? Category);

internal sealed record CreatedLoanPayment(LoanPayment Payment, Category? Category);

/// <summary>
/// Shared account, category and construction rules for standalone transactions, transfers and
/// loan payments. Endpoints and the recurring processor both go through here so generated
/// transactions obey exactly the same rules as manually created ones.
/// </summary>
internal static class TransactionCreation
{
    public static async Task<Result<CreatedTransaction>> CreateSingleAsync(
        ClovanceDbContext context,
        TransactionType type,
        decimal amount,
        string description,
        Guid accountId,
        Guid? categoryId,
        DateOnly date,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (type is not (TransactionType.Income or TransactionType.Expense))
        {
            return Result<CreatedTransaction>.Failure(AppErrors.Transactions.TypeInvalid());
        }

        var accountResult = await ResolveIncomeExpenseAccountAsync(context, accountId, cancellationToken);

        if (accountResult.IsFailure)
        {
            return Result<CreatedTransaction>.Failure(accountResult.Error!);
        }

        var requiredCategoryType = type == TransactionType.Income
            ? CategoryType.Income
            : CategoryType.Expense;

        var categoryResult = await CategoryAssignment.ResolveAsync(
            context,
            categoryId,
            requiredCategoryType,
            cancellationToken);

        if (categoryResult.IsFailure)
        {
            return Result<CreatedTransaction>.Failure(categoryResult.Error!);
        }

        var transaction = Transaction.Create(
            amount,
            type,
            description,
            accountId,
            date,
            userId);

        transaction.ChangeCategory(categoryResult.Value?.Id, userId);

        return Result<CreatedTransaction>.Success(new CreatedTransaction(transaction, categoryResult.Value));
    }

    public static async Task<Result<Transfer>> CreateTransferAsync(
        ClovanceDbContext context,
        decimal amount,
        string description,
        Guid fromAccountId,
        Guid toAccountId,
        DateOnly date,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var fromResult = await ResolveTransferAccountAsync(context, fromAccountId, cancellationToken);

        if (fromResult.IsFailure)
        {
            return Result<Transfer>.Failure(fromResult.Error!);
        }

        var toResult = await ResolveTransferAccountAsync(context, toAccountId, cancellationToken);

        if (toResult.IsFailure)
        {
            return Result<Transfer>.Failure(toResult.Error!);
        }

        var transfer = Transaction.CreateTransfer(
            amount,
            description,
            fromAccountId,
            toAccountId,
            date,
            userId);

        return Result<Transfer>.Success(transfer);
    }

    public static async Task<Result<CreatedLoanPayment>> CreateLoanPaymentAsync(
        ClovanceDbContext context,
        decimal amount,
        decimal principalAmount,
        string description,
        Guid fromAccountId,
        Guid toAccountId,
        Guid? categoryId,
        DateOnly date,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var fromResult = await ResolveFromLoanPaymentAccountAsync(context, fromAccountId, cancellationToken);

        if (fromResult.IsFailure)
        {
            return Result<CreatedLoanPayment>.Failure(fromResult.Error!);
        }

        var toResult = await ResolveToLoanPaymentAccountAsync(context, toAccountId, cancellationToken);

        if (toResult.IsFailure)
        {
            return Result<CreatedLoanPayment>.Failure(toResult.Error!);
        }

        if (categoryId.HasValue && toResult.Value.Type == AccountType.CreditCard)
        {
            return Result<CreatedLoanPayment>.Failure(
                AppErrors.Categories.NotAllowedForCreditCardPayment());
        }

        var categoryResult = await CategoryAssignment.ResolveAsync(
            context,
            categoryId,
            CategoryType.Expense,
            cancellationToken);

        if (categoryResult.IsFailure)
        {
            return Result<CreatedLoanPayment>.Failure(categoryResult.Error!);
        }

        var category = categoryResult.Value;

        var loanPayment = Transaction.CreateLoanPayment(
            amount,
            principalAmount,
            description,
            fromAccountId,
            toAccountId,
            date,
            userId);

        loanPayment.From.ChangeCategory(category?.Id, userId);
        loanPayment.To.ChangeCategory(category?.Id, userId);

        return Result<CreatedLoanPayment>.Success(new CreatedLoanPayment(loanPayment, category));
    }

    /// <summary>Validates the accounts and category of a recurring rule without creating transactions.</summary>
    public static async Task<Result> ValidateRecurringTemplateAsync(
        ClovanceDbContext context,
        TransactionType type,
        Guid accountId,
        Guid? toAccountId,
        Guid? categoryId,
        CancellationToken cancellationToken)
    {
        switch (type)
        {
            case TransactionType.Income:
            case TransactionType.Expense:
            {
                var accountResult = await ResolveIncomeExpenseAccountAsync(context, accountId, cancellationToken);

                if (accountResult.IsFailure)
                {
                    return Result.Failure(accountResult.Error!);
                }

                var requiredCategoryType = type == TransactionType.Income
                    ? CategoryType.Income
                    : CategoryType.Expense;

                var categoryResult = await CategoryAssignment.ResolveAsync(
                    context,
                    categoryId,
                    requiredCategoryType,
                    cancellationToken);

                return categoryResult.IsFailure
                    ? Result.Failure(categoryResult.Error!)
                    : Result.Success();
            }

            case TransactionType.Transfer:
            {
                if (!toAccountId.HasValue)
                {
                    return Result.Failure(AppErrors.Accounts.InvalidAccount());
                }

                var fromResult = await ResolveTransferAccountAsync(context, accountId, cancellationToken);

                if (fromResult.IsFailure)
                {
                    return Result.Failure(fromResult.Error!);
                }

                var toResult = await ResolveTransferAccountAsync(
                    context,
                    toAccountId.Value,
                    cancellationToken);

                return toResult.IsFailure
                    ? Result.Failure(toResult.Error!)
                    : Result.Success();
            }

            case TransactionType.LoanPayment:
            {
                if (!toAccountId.HasValue)
                {
                    return Result.Failure(AppErrors.Accounts.InvalidAccount());
                }

                var fromResult = await ResolveFromLoanPaymentAccountAsync(context, accountId, cancellationToken);

                if (fromResult.IsFailure)
                {
                    return Result.Failure(fromResult.Error!);
                }

                var toResult = await ResolveToLoanPaymentAccountAsync(
                    context,
                    toAccountId.Value,
                    cancellationToken);

                if (toResult.IsFailure)
                {
                    return Result.Failure(toResult.Error!);
                }

                if (categoryId.HasValue && toResult.Value.Type == AccountType.CreditCard)
                {
                    return Result.Failure(AppErrors.Categories.NotAllowedForCreditCardPayment());
                }

                var categoryResult = await CategoryAssignment.ResolveAsync(
                    context,
                    categoryId,
                    CategoryType.Expense,
                    cancellationToken);

                return categoryResult.IsFailure
                    ? Result.Failure(categoryResult.Error!)
                    : Result.Success();
            }

            default:
                return Result.Failure(AppErrors.Transactions.TypeInvalid());
        }
    }

    private static async Task<Result<Account>> ResolveIncomeExpenseAccountAsync(
        ClovanceDbContext context,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var account = await context
            .Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == AccountId.Create(accountId), cancellationToken);

        if (account is null)
        {
            return Result<Account>.Failure(AppErrors.Accounts.AccountNotFound());
        }

        if (account.IsDeleted || !account.CanBeUsedForIncomeOrExpense)
        {
            return Result<Account>.Failure(AppErrors.Accounts.InvalidAccount());
        }

        return Result<Account>.Success(account);
    }

    private static async Task<Result<Account>> ResolveTransferAccountAsync(
        ClovanceDbContext context,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var account = await context
            .Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == AccountId.Create(accountId), cancellationToken);

        if (account is null)
        {
            return Result<Account>.Failure(AppErrors.Accounts.AccountNotFound());
        }

        if (account.IsDeleted || !account.CanBeUsedForTransfer)
        {
            return Result<Account>.Failure(AppErrors.Accounts.InvalidAccount());
        }

        return Result<Account>.Success(account);
    }

    private static async Task<Result<Account>> ResolveFromLoanPaymentAccountAsync(
        ClovanceDbContext context,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var account = await context
            .Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == AccountId.Create(accountId), cancellationToken);

        if (account is null)
        {
            return Result<Account>.Failure(AppErrors.Accounts.AccountNotFound());
        }

        if (account.IsDeleted || !account.CanBeUsedForFromLoanPayment)
        {
            return Result<Account>.Failure(AppErrors.Accounts.InvalidAccount());
        }

        return Result<Account>.Success(account);
    }

    private static async Task<Result<Account>> ResolveToLoanPaymentAccountAsync(
        ClovanceDbContext context,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var account = await context
            .Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == AccountId.Create(accountId), cancellationToken);

        if (account is null)
        {
            return Result<Account>.Failure(AppErrors.Accounts.AccountNotFound());
        }

        if (account.IsDeleted || !account.CanBeUsedForToLoanPayment)
        {
            return Result<Account>.Failure(AppErrors.Accounts.InvalidAccount());
        }

        return Result<Account>.Success(account);
    }
}
