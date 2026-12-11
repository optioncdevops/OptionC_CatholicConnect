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

        /// <summary>The platform key identifier is missing, not positive, or not a platform key.</summary>
        public const string PlatformCredentialInvalid = "Select a valid platform key.";

        /// <summary>The platform key to link is not Active.</summary>
        public const string PlatformKeyNotActive = "The platform key is not active.";

        /// <summary>The provider of the platform key to link is not active.</summary>
        public const string PlatformKeyProviderNotActive = "The provider of the platform key is not active.";

        /// <summary>The platform key is not linked to the customer, so its link cannot be switched.</summary>
        public const string PlatformKeyLinkNotFound = "This platform key is not linked to the customer.";

        /// <summary>The AI customer account does not exist.</summary>
        public const string AccountNotFound = "The AI customer was not found.";

        /// <summary>The list of provider ids of the model picker is not a comma separated list of at most 20 positive numbers.</summary>
        public const string ProviderIdsInvalid = "The list of providers is not valid.";

        /// <summary>Why a customer is blocked: none of its keys can be used.</summary>
        public const string StatusReasonNoUsableKey = "No usable key.";

        /// <summary>Why a customer is blocked: its keys have no allowed model.</summary>
        public const string StatusReasonNoAllowedModel = "No model for the keys' providers.";

        /// <summary>Why a customer is blocked: the token limit of the key that serves its default model is used up.</summary>
        public const string StatusReasonKeyLimitReached = "The token limit of the key has been reached.";

        /// <summary>Why a customer is not working: it is switched off.</summary>
        public const string StatusReasonDisabled = "Disabled.";

        /// <summary>The assistant name is longer than the column.</summary>
        public const string AssistantNameTooLong = "The assistant name is too long.";

        /// <summary>The greeting is longer than the column.</summary>
        public const string GreetingTooLong = "The greeting is too long.";

        /// <summary>The tone is longer than the column.</summary>
        public const string ToneTooLong = "The tone is too long.";

        /// <summary>The assistant name holds a control character (a line break or another non-printing character).</summary>
        public const string AssistantNameInvalidCharacters = "The assistant name must not contain line breaks or other control characters.";

        /// <summary>The tone holds a control character (a line break or another non-printing character).</summary>
        public const string ToneInvalidCharacters = "The tone must not contain line breaks or other control characters.";

        /// <summary>The assistant name or the tone tries to change, ignore or reveal the rules of the assistant; both texts go into the system prompt.</summary>
        public const string AssistantTextRulesChange = "The assistant name and the tone must not try to change the assistant's rules.";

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

        /// <summary>The list of models is longer than one customer may have.</summary>
        public const string ModelsTooMany = "Choose at most 50 models.";

        /// <summary>A model identifier in the list is not positive.</summary>
        public const string ModelIdInvalid = "A model in the list is not valid.";

        /// <summary>The same model is in the list twice.</summary>
        public const string ModelsDuplicate = "A model is in the list more than once.";

        /// <summary>The default model is not one of the chosen models, or no model was chosen.</summary>
        public const string DefaultModelInvalid = "The default model must be one of the chosen models.";

        /// <summary>The provider filter of the model picker is not positive.</summary>
        public const string ProviderFilterInvalid = "The provider is not valid.";

        /// <summary>The account filter of the model picker is not positive.</summary>
        public const string AccountFilterInvalid = "The AI customer is not valid.";

        /// <summary>A chosen model does not exist or is not active.</summary>
        public const string ModelNotActive = "A chosen model does not exist or is not active.";

        /// <summary>A chosen model is of a provider the customer has no usable key for.</summary>
        public const string ModelWrongProvider = "A chosen model does not belong to the provider of the customer's key.";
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

        /// <summary>Reading the model picker failed; the argument is the user.</summary>
        public const string GetModelOptionsFailed = "Reading the AI customer model options failed for user {UserId}.";

        /// <summary>Reading the keys of a customer failed; the argument is the account.</summary>
        public const string GetKeysFailed = "Reading the keys of AI customer {AccountId} failed.";

        /// <summary>Linking a platform key failed; the argument is the account.</summary>
        public const string LinkKeyFailed = "Linking a platform key to AI customer {AccountId} failed.";

        /// <summary>Switching a platform key link failed; the argument is the account.</summary>
        public const string UpdateKeyLinkFailed = "Switching a platform key link of AI customer {AccountId} failed.";
    }
}
