using Clovance.ApiService.Shared;
using FluentValidation.Results;

namespace Clovance.ApiService.Features.Shared;

public static class AppErrors
{
    public static class Common
    {
        public static Error ValidationFailed(IEnumerable<ValidationFailure> failures)
        {
            var errors = failures
                .Where(f => f is not null)
                .GroupBy(f => f.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => new
                    {
                        codes = group
                            .Select(f => NormalizeValidationErrorCode(f.ErrorCode))
                            .Distinct()
                            .ToArray()
                    });

            return new Error(
                ErrorCodes.Common.ValidationFailed,
                "Validation failed.",
                StatusCodes.Status400BadRequest,
                new Dictionary<string, object?>
                {
                    ["errors"] = errors
                });
        }

        private static string NormalizeValidationErrorCode(string? errorCode)
        {
            if (string.IsNullOrWhiteSpace(errorCode))
            {
                return ErrorCodes.Common.ValidationFailed;
            }

            return errorCode.Contains('.', StringComparison.Ordinal)
                ? errorCode
                : ErrorCodes.Common.ValidationFailed;
        }

        public static Error StaleData() =>
            CreateConflict(ErrorCodes.Common.StaleData, "The record was modified by someone else.");
    }

    public static class Auth
    {
        public static Error EmailSendFailed() =>
            CreateConflict(ErrorCodes.Auth.EmailSendFailed, "Failed to send email.");

        public static Error InvalidCredentials() =>
            CreateUnauthorized(ErrorCodes.Auth.InvalidCredentials, "Invalid credentials.");

        public static Error AccountLocked() =>
            CreateLocked(ErrorCodes.Auth.AccountLocked, "Account is locked due to repeated failed login attempts.");

        public static Error UserNotAuthenticated() =>
            CreateUnauthorized(ErrorCodes.Auth.UserNotAuthenticated, "User is not authenticated.");

        public static Error UserNotFound() =>
            CreateNotFound(ErrorCodes.Auth.UserNotFound, "User not found.");

        public static Error UserDeletionFailed() =>
            CreateConflict(ErrorCodes.Auth.UserDeletionFailed, "Failed to delete user.");

        public static Error UserUpdateFailed() =>
            CreateConflict(ErrorCodes.Auth.UserUpdateFailed, "Failed to update user.");

        public static Error InvitationInvalidOrExpired() =>
            CreateUnauthorized(ErrorCodes.Auth.InvitationInvalidOrExpired, "Invalid or expired invitation.");

        public static Error PasswordResetFailed(string details) =>
            CreateConflict(ErrorCodes.Auth.PasswordChangeFailed, $"Failed to reset password: {details}");

        public static Error PasswordResetInvalidOrExpiredResetToken() =>
            CreateBadRequest(ErrorCodes.Auth.PasswordResetInvalidOrExpiredResetToken, "Invalid or expired password reset token.");

        public static Error UserAlreadyExists() =>
            CreateConflict(ErrorCodes.Auth.UserAlreadyExists, "A user with this email already exists.");

        public static Error ActiveInvitationAlreadyExists() =>
            CreateConflict(ErrorCodes.Auth.ActiveInvitationAlreadyExists, "There is already an active invitation for this email.");

        public static Error PasswordChangeFailed(string details) =>
            CreateConflict(ErrorCodes.Auth.PasswordChangeFailed, $"Failed to change password: {details}");

        public static Error UserCreationFailed(string details) =>
            CreateConflict(ErrorCodes.Auth.UserCreationFailed, $"Failed to create user: {details}");

        public static Error SetupAlreadyBeenCompleted() =>
            CreateConflict(ErrorCodes.Auth.SetupAlreadyBeenCompleted, "Setup has already been completed.");
        
        public static Error SetupIsNotCompleted() =>
            CreateConflict(ErrorCodes.Auth.SetupIsNotCompleted, "Setup is not completed.");

        public static Error EmailNotConfigured() =>
            CreateConflict(ErrorCodes.Auth.EmailNotConfigured, "Email service is not configured.");
    }

    public static class Accounts
    {
        public static Error AccountNotFound() =>
            CreateNotFound(ErrorCodes.Accounts.AccountNotFound, "Account not found.");

        public static Error AccountNameRequired() =>
            CreateBadRequest(ErrorCodes.Accounts.AccountNameRequired, "Account name is required.");

        public static Error InvalidAccount() =>
            CreateBadRequest(ErrorCodes.Accounts.AccountTypeInvalid, "Invalid Account type");

        public static Error OpeningBalanceSignInvalid() =>
            CreateBadRequest(
                ErrorCodes.Accounts.AccountOpeningBalanceSignInvalid,
                "A loan or mortgage opening balance cannot be positive.");
    }

    public static class Categories
    {
        public static Error CategoryNotFound() =>
            CreateNotFound(ErrorCodes.Categories.CategoryNotFound, "Category not found.");

        public static Error NameDuplicate() =>
            CreateConflict(
                ErrorCodes.Categories.CategoryNameDuplicate,
                "A category with the same name already exists at this level.");

        public static Error ParentNotFound() =>
            CreateBadRequest(ErrorCodes.Categories.CategoryParentNotFound, "Parent category not found.");

        public static Error ParentTypeMismatch() =>
            CreateBadRequest(
                ErrorCodes.Categories.CategoryParentTypeMismatch,
                "A parent category must have the same type as its child.");

        public static Error ParentArchived() =>
            CreateConflict(
                ErrorCodes.Categories.CategoryParentArchived,
                "The parent category is archived. Restore it first.");

        public static Error MaxDepthExceeded() =>
            CreateBadRequest(
                ErrorCodes.Categories.CategoryMaxDepthExceeded,
                "Categories can only be nested one level deep.");

        public static Error HasChildren() =>
            CreateConflict(
                ErrorCodes.Categories.CategoryHasChildren,
                "A category with active children cannot be archived.");

        public static Error InUse() =>
            CreateConflict(
                ErrorCodes.Categories.CategoryInUse,
                "The category is in use. Provide a category to reassign its transactions to.");

        public static Error Archived() =>
            CreateBadRequest(ErrorCodes.Categories.CategoryArchived, "Archived categories cannot be used.");

        public static Error AlreadyArchived() =>
            CreateConflict(ErrorCodes.Categories.CategoryAlreadyArchived, "The category is already archived.");

        public static Error NotAllowedForTransactionType() =>
            CreateBadRequest(
                ErrorCodes.Categories.CategoryNotAllowedForType,
                "This transaction type cannot have a category.");

        public static Error NotAllowedForCreditCardPayment() =>
            CreateBadRequest(
                ErrorCodes.Categories.CategoryNotAllowedForCreditCardPayment,
                "A credit card payment cannot have a category.");

        public static Error TypeMismatch() =>
            CreateBadRequest(
                ErrorCodes.Categories.CategoryTypeMismatch,
                "The category type does not match the transaction type.");
    }

    public static class Transactions
    {
        public static Error TransactionNotFound() =>
            CreateNotFound(ErrorCodes.Transactions.TransactionNotFound, "Transaction not found.");

        public static Error TypeInvalid() =>
            CreateBadRequest(ErrorCodes.Transactions.TypeInvalid, "Transaction type is invalid for this endpoint.");

        public static Error TypeTransitionNotAllowed() =>
            CreateBadRequest(ErrorCodes.Transactions.TypeTransitionNotAllowed, "Transaction type transition is not allowed.");

        public static Error DateRequired() =>
            CreateBadRequest(ErrorCodes.Transactions.DateRequired, "Date is required.");
    }

    public static class RecurringTransactions
    {
        public static Error NotFound() =>
            CreateNotFound(ErrorCodes.RecurringTransactions.NotFound, "Recurring transaction not found.");

        public static Error CompletedCannotBeChanged() =>
            CreateConflict(
                ErrorCodes.RecurringTransactions.CompletedCannotBeChanged,
                "Completed recurring transactions cannot be paused or resumed.");
    }

    private static Error CreateUnauthorized(string code, string description) =>
        new(code, description, StatusCodes.Status401Unauthorized);

    private static Error CreateConflict(string code, string description) =>
        new(code, description, StatusCodes.Status409Conflict);

    private static Error CreateBadRequest(string code, string description) =>
        new(code, description, StatusCodes.Status400BadRequest);

    private static Error CreateNotFound(string code, string description) =>
        new(code, description, StatusCodes.Status404NotFound);

    private static Error CreateForbidden(string code, string description) =>
        new(code, description, StatusCodes.Status403Forbidden);

    private static Error CreateLocked(string code, string description) =>
        new(code, description, StatusCodes.Status423Locked);
}
