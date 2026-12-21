namespace Clovance.ApiService.Shared;

public static class ErrorCodes
{
    public static class Common
    {
        public const string ValidationFailed = "common.validation_failed";
        public const string UnexpectedError = "common.unexpected_error";
        public const string Forbidden = "common.forbidden";
        public const string Unauthorized = "common.unauthorized";
        public const string TooManyRequests = "common.too_many_requests";
        public const string StaleData = "common.stale_data";
    }

    public static class Auth
    {
        public const string EmailSendFailed = "auth.email.send_failed";
        public const string InvalidCredentials = "auth.invalid_credentials";
        public const string AccountLocked = "auth.account_locked";
        public const string UserNotAuthenticated = "auth.user.not_authenticated";
        public const string UserNotFound = "auth.user.not_found";
        public const string UserUpdateFailed = "auth.user.update_failed";
        public const string UserDeletionFailed = "auth.user.deletion_failed";
        public const string UserAlreadyExists = "auth.user.already_exists";
        public const string UserCreationFailed = "auth.user.creation_failed";

        public const string UserIdRequired = "auth.user_id.required";
        public const string UserIdInvalid = "auth.user_id.invalid";

        public const string SetupAlreadyBeenCompleted = "auth.setup.already_been_completed";
        public const string SetupIsNotCompleted = "auth.setup.is_not_completed";

        public const string InvitationInvalidOrExpired = "auth.invitation.invalid_or_expired";
        public const string ActiveInvitationAlreadyExists = "auth.invitation.active_already_exists";

        public const string PasswordChangeFailed = "auth.password.change_failed";

        public const string CurrentPasswordRequired = "auth.current_password.required";
        public const string NewPasswordRequired = "auth.new_password.required";
        public const string EmailRequired = "auth.email.required";
        public const string EmailInvalid = "auth.email.invalid";
        public const string InvitationTokenRequired = "auth.invitation_token.required";

        public const string PasswordResetTokenRequired = "auth.password_reset_token.required";
        public const string PasswordResetInvalidOrExpiredResetToken = "auth.password_reset.invalid_or_expired_reset_token";

        public const string PasswordRequired = "auth.password.required";
        public const string PasswordMinLength = "auth.password.min_length";
        public const string PasswordMissingDigit = "auth.password.missing_digit";
        public const string PasswordMissingLowercase = "auth.password.missing_lowercase";
        public const string PasswordMissingUppercase = "auth.password.missing_uppercase";
        public const string PasswordMissingNonAlphanumeric = "auth.password.missing_non_alphanumeric";

        public const string EmailNotConfigured = "auth.email.not_configured";

        public static class FirstName
        {
            public const string Required = "auth.first_name.required";
            public const string MaxLength = "auth.first_name.max_length";
        }

        public static class LastName
        {
            public const string Required = "auth.last_name.required";
            public const string MaxLength = "auth.last_name.max_length";
        }
    }

    public static class Accounts
    {
        public const string AccountIdRequired = "accounts.account.id_required";
        public const string AccountNotFound = "accounts.account.not_found";
        public const string AccountNameRequired = "accounts.account.name.required";
        public const string AccountNameMaxLength = "accounts.account.name.max_length";
        public const string AccountCurrencyInvalid = "accounts.account.currency.invalid";
        public const string AccountTypeInvalid = "accounts.accountTypeInvalid";
        public const string AccountOpeningDateRequired = "accounts.account.opening_date.required";
        public const string AccountOpeningDescriptionRequired = "accounts.account.opening_description.required";
        public const string AccountOpeningBalanceSignInvalid = "accounts.account.opening_balance.sign_invalid";
    }

    public static class Categories
    {
        public const string CategoryIdRequired = "categories.id.required";
        public const string CategoryNotFound = "categories.not_found";
        public const string CategoryNameRequired = "categories.name.required";
        public const string CategoryNameMaxLength = "categories.name.max_length";
        public const string CategoryNameDuplicate = "categories.name.duplicate";
        public const string CategoryTypeInvalid = "categories.type.invalid";
        public const string CategoryParentNotFound = "categories.parent.not_found";
        public const string CategoryParentArchived = "categories.parent.archived";
        public const string CategoryParentTypeMismatch = "categories.parent.type_mismatch";
        public const string CategoryMaxDepthExceeded = "categories.max_depth_exceeded";
        public const string CategoryHasChildren = "categories.has_children";
        public const string CategoryInUse = "categories.in_use";
        public const string CategoryArchived = "categories.archived";
        public const string CategoryAlreadyArchived = "categories.already_archived";
        public const string CategoryColorInvalid = "categories.color.invalid";
        public const string CategoryNotAllowedForType = "categories.not_allowed_for_transaction_type";
        public const string CategoryNotAllowedForCreditCardPayment = "categories.not_allowed_for_credit_card_payment";
        public const string CategoryTypeMismatch = "categories.transaction_type_mismatch";
        public const string ReorderItemsRequired = "categories.reorder.items_required";
        public const string ReorderItemIdRequired = "categories.reorder.item_id.required";
        public const string ReorderSortOrderInvalid = "categories.reorder.sort_order.invalid";
    }

    public static class Transactions
    {
        public const string TransactionIdRequired = "transactions.transaction.id_required";
        public const string TransactionNotFound = "transactions.transaction.not_found";
        public const string DescriptionRequired = "transactions.transaction.description.required";
        public const string DescriptionMaxLength = "transactions.transaction.description.max_length";
        public const string DescriptionQueryTooShort = "transactions.description_query.too_short";
        public const string DescriptionSuggestionsLimitInvalidRange = "transactions.description_suggestions.limit_invalid_range";
        public const string AmountRequired = "transactions.transaction.amount.required";
        public const string AmountInvalid = "transactions.transaction.amount.invalid";
        public const string PrincipalAmountRequired = "transactions.transaction.principal_amount.required";
        public const string DateRequired = "transactions.transaction.date.required";
        public const string MonthInvalidRange = "transactions.month.invalid_range";
        public const string DateFromDateToMustComeTogether = "transactions.date_from_date_to.must_come_together";
        public const string PageSizeInvalidRange = "transactions.page_size.invalid_range";
        public const string CursorMustComeTogether = "transactions.cursor.must_come_together";
        public const string TypeInvalid = "transactions.type.invalid";
        public const string TypeTransitionNotAllowed = "transactions.type.transition_not_allowed";
        public const string AmountSignTypeMismatch = "transactions.amount_sign_type.mismatch";
        public const string AccountsMustBeDifferent = "transactions.accounts.must_be_different";
        public const string PrincipalAmountMustBeLessThanOrEqualToAmount = "transactions.principal_amount.must_be_less_than_or_equal_to_amount";
    }

    public static class RecurringTransactions
    {
        public const string IdRequired = "recurringTransactions.id.required";
        public const string NotFound = "recurringTransactions.not_found";
        public const string TypeInvalid = "recurringTransactions.type.invalid";
        public const string FrequencyInvalid = "recurringTransactions.frequency.invalid";
        public const string IntervalInvalid = "recurringTransactions.interval.invalid";
        public const string StartDateRequired = "recurringTransactions.start_date.required";
        public const string EndDateBeforeStart = "recurringTransactions.end_date.before_start";
        public const string CompletedCannotBeChanged = "recurringTransactions.completed_cannot_be_changed";
    }
}
