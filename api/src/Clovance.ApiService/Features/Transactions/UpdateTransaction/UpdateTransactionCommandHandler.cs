using System.Security.Claims;
using Clovance.ApiService.Domain.Accounts;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Transactions.UpdateTransaction;

public class UpdateTransactionCommandHandler : IHandler<UpdateTransactionCommand, Result<UpdateTransactionResult>>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;

    public UpdateTransactionCommandHandler(ClovanceDbContext context, IHttpContextAccessor contextAccessor)
    {
        _context = context;
        _contextAccessor = contextAccessor;
    }

    public async Task<Result<UpdateTransactionResult>> HandleAsync(UpdateTransactionCommand command, CancellationToken cancellationToken)
    {
        var transaction = await _context
            .Transactions
            .FindAsync(TransactionId.Create(command.Transaction.Id), cancellationToken);

        if (transaction is null)
        {
            return Result<UpdateTransactionResult>.Failure(AppErrors.Transactions.TransactionNotFound());
        }

        // Transfers and loan payments are pairs of rows that must be edited together through
        // their own endpoints. The generic endpoint only manages standalone rows.
        if (transaction.Type is TransactionType.Transfer or TransactionType.LoanPayment)
        {
            return Result<UpdateTransactionResult>.Failure(AppErrors.Transactions.TypeInvalid());
        }

        // Same rule for the requested type: this endpoint only accepts standalone rows. The
        // check lives here rather than in the validator so the client gets the specific code
        // instead of the generic validation failure.
        if (command.Transaction.Type is not (TransactionType.Income or TransactionType.Expense or TransactionType.OpeningBalance))
        {
            return Result<UpdateTransactionResult>.Failure(AppErrors.Transactions.TypeInvalid());
        }

        // An opening balance feeds the account balance for every later period, so turning it
        // into an income or expense (or the reverse) would rewrite the Summary retroactively.
        if (command.Transaction.Type != transaction.Type
            && !IsIncomeExpenseFlip(transaction.Type, command.Transaction.Type))
        {
            return Result<UpdateTransactionResult>.Failure(AppErrors.Transactions.TypeTransitionNotAllowed());
        }

        var account = await _context
            .Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == AccountId.Create(command.Transaction.AccountId), cancellationToken);

        if (account is null)
        {
            return Result<UpdateTransactionResult>.Failure(AppErrors.Accounts.AccountNotFound());
        }

        if ((account.CanBeUsedForIncomeOrExpense is false && command.Transaction.Type != TransactionType.OpeningBalance)
            || (command.Transaction.Type == TransactionType.OpeningBalance && !command.Transaction.AccountId.Equals(transaction.AccountId.Value)))
        {
            return Result<UpdateTransactionResult>.Failure(AppErrors.Accounts.InvalidAccount());
        }

        var userId = Guid.TryParse(
            _contextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var parsedUserId) ?
                parsedUserId :
                Guid.Empty;

        if (userId == Guid.Empty)
        {
            return Result<UpdateTransactionResult>.Failure(AppErrors.Auth.UserNotAuthenticated());
        }

        Category? category = null;

        if (command.Transaction.Type == TransactionType.OpeningBalance)
        {
            if (command.Transaction.CategoryId.HasValue)
            {
                return Result<UpdateTransactionResult>.Failure(AppErrors.Categories.NotAllowedForTransactionType());
            }
        }
        else
        {
            var requiredCategoryType = command.Transaction.Type == TransactionType.Income
                ? CategoryType.Income
                : CategoryType.Expense;

            var categoryResult = await CategoryAssignment.ResolveAsync(
                _context,
                command.Transaction.CategoryId,
                requiredCategoryType,
                cancellationToken);

            if (categoryResult.IsFailure)
            {
                return Result<UpdateTransactionResult>.Failure(categoryResult.Error!);
            }

            category = categoryResult.Value;
        }

        transaction.ChangeDate(TransactionDate.Create(command.Transaction.Date), userId);
        transaction.ChangeType(command.Transaction.Type, userId);
        transaction.ChangeAmount(TransactionAmount.Create(command.Transaction.Amount), userId);
        transaction.ChangeDescription(TransactionDescription.Create(command.Transaction.Description), userId);
        transaction.MoveToAccount(AccountId.Create(command.Transaction.AccountId), userId);
        transaction.ChangeCategory(category?.Id, userId);

        // The client states the version it based its edit on. If the row changed since then
        // the UPDATE matches no rows and EF throws, which is turned into a 409 instead of
        // silently overwriting the concurrent change.
        _context.Entry(transaction).Property(x => x.Xmin).OriginalValue = command.Transaction.Version;

        try
        {
            _context.Transactions.Update(transaction);
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<UpdateTransactionResult>.Failure(AppErrors.Common.StaleData());
        }

        return Result<UpdateTransactionResult>.Success(
            new UpdateTransactionResult(transaction.ToDto(category: category)));
    }

    private static bool IsIncomeExpenseFlip(TransactionType stored, TransactionType requested) =>
        (stored, requested) is (TransactionType.Income, TransactionType.Expense)
            or (TransactionType.Expense, TransactionType.Income);
}
