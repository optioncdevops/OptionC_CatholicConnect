namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// User-facing texts of the AI Customers pages: the validation messages and the outcomes the service maps to a status code. Sentence case.
    /// </summary>
    public static class AICustomerMessages
    {
        /// <summary>The account identifier is missing or not positive.</summary>
        public const string IdRequired = "Select an AI customer.";

        /// <summary>The kind of customer is neither a diocese nor a parish.</summary>
        public const string TenantTypeInvalid = "Select whether the customer is a diocese or a parish.";

        /// <summary>A diocese account needs its diocese.</summary>
        public const string DioceseRequired = "Select the diocese.";

        /// <summary>A parish account needs its parish.</summary>
        public const string ParishRequired = "Select the parish.";

        /// <summary>The default language is not en, es or auto.</summary>
        public const string LanguageInvalid = "Select English, Spanish or automatic.";

        /// <summary>The key mode is neither the platform key nor the client key.</summary>
        public const string KeyModeInvalid = "Select the platform key or the customer's own key.";

        /// <summary>The platform key identifier is not positive.</summary>
        public const string PlatformCredentialInvalid = "Select a valid platform key.";

        /// <summary>The assistant name is longer than the column.</summary>
        public const string AssistantNameTooLong = "The assistant name is too long.";

        /// <summary>The greeting is longer than the column.</summary>
        public const string GreetingTooLong = "The greeting is too long.";

        /// <summary>The tone is longer than the column.</summary>
        public const string ToneTooLong = "The tone is too long.";

        /// <summary>A support text is longer than the column.</summary>
        public const string SupportTextTooLong = "The support text is too long.";

        /// <summary>The consent fields are filled in part.</summary>
        public const string ConsentIncomplete = "Enter the policy version, who accepted it and the date together, or leave all three empty.";

        /// <summary>A consent field is longer than its column.</summary>
        public const string ConsentTextTooLong = "A consent field is too long.";

        /// <summary>The status filter is not 1 to 4.</summary>
        public const string StatusInvalid = "The status filter is not valid.";

        /// <summary>The account is already set up for this diocese or parish.</summary>
        public const string AlreadyExists = "An AI customer already exists for this diocese or parish.";

        /// <summary>The diocese or parish does not exist or is deleted.</summary>
        public const string CustomerNotFound = "The diocese or parish was not found.";

        /// <summary>The user identifier is missing or not positive.</summary>
        public const string UserRequired = "Select a user.";

        /// <summary>The list of users is longer than one request may carry.</summary>
        public const string TooManyUsers = "Too many users were sent in one request.";

        /// <summary>A user identifier in the list is not positive.</summary>
        public const string UserIdInvalid = "A user in the list is not valid.";

        /// <summary>The account does not exist, or the user is outside its scope.</summary>
        public const string UserNotInScope = "The user is not in the scope of this AI customer.";
    }

    /// <summary>
    /// Log templates written by the AI Customers services.
    /// </summary>
    public static class AICustomerLogMessages
    {
        /// <summary>Reading the list failed; the argument is the user.</summary>
        public const string GetListFailed = "Reading the AI customers failed for user {UserId}.";

        /// <summary>Reading one customer failed; the argument is the account.</summary>
        public const string GetByIdFailed = "Reading AI customer {AccountId} failed.";

        /// <summary>Adding a customer failed; the argument is the user.</summary>
        public const string SaveFailed = "Adding an AI customer failed for user {UserId}.";

        /// <summary>Updating a customer failed; the argument is the account.</summary>
        public const string UpdateFailed = "Updating AI customer {AccountId} failed.";

        /// <summary>Reading the users of a customer failed; the argument is the account.</summary>
        public const string GetUsersFailed = "Reading the users of AI customer {AccountId} failed.";

        /// <summary>Allowing or stopping one user of a customer failed; the argument is the account.</summary>
        public const string UpdateUserFailed = "Allowing or stopping a user of AI customer {AccountId} failed.";

        /// <summary>Saving the users of a customer failed; the argument is the account.</summary>
        public const string SaveUsersFailed = "Saving the users of AI customer {AccountId} failed.";
    }
}
