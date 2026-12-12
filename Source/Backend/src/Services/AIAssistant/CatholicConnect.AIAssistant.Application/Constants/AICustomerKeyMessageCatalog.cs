namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// User-facing texts of the AI Keys page: the validation messages and the outcomes the service maps to a status code. Sentence case.
    /// </summary>
    public static class AICustomerKeyMessages
    {
        /// <summary>The provider identifier is missing or not positive.</summary>
        public const string ProviderRequired = "Select a provider.";

        /// <summary>The provider does not exist or is not active.</summary>
        public const string ProviderInvalid = "Select an active provider.";

        /// <summary>The API key is empty.</summary>
        public const string ApiKeyRequired = "Enter the API key.";

        /// <summary>The API key is shorter than any real key.</summary>
        public const string ApiKeyTooShort = "The API key is too short.";

        /// <summary>The API key is longer than the limit.</summary>
        public const string ApiKeyTooLong = "The API key is too long.";

        /// <summary>The API key holds a space, a line break or another control character.</summary>
        public const string ApiKeyInvalidCharacters = "The API key must not contain spaces, line breaks or control characters.";

        /// <summary>The label is longer than the column.</summary>
        public const string LabelTooLong = "The label is too long.";

        /// <summary>The AI customer of the key does not exist.</summary>
        public const string AccountNotFound = "The AI customer was not found.";

        /// <summary>The master key is not set or is not a valid 256-bit key, so a client key cannot be saved.</summary>
        public const string EncryptionKeyNotConfigured = "The encryption key is not configured.";

        /// <summary>The master key that encrypted a stored key is neither the current one nor a supplied previous one (or the previous one is not a valid 256-bit key), so the stored key cannot be read.</summary>
        public const string EncryptionKeyIdUnknown = "The encryption key of this API key is not available.";

        /// <summary>The key to enable or disable does not exist.</summary>
        public const string KeyNotFound = "The key was not found.";

        /// <summary>The key identifier is missing or not positive.</summary>
        public const string KeyIdRequired = "Select the key.";

        /// <summary>Staff asked for a status other than Active or Disabled (Invalid is set only by a connection test).</summary>
        public const string StatusInvalid = "Select Active or Disabled.";

        /// <summary>A list filter (account, provider, source or status) is not a valid value.</summary>
        public const string FilterInvalid = "The filter is not valid.";

        /// <summary>The label of a platform key is empty.</summary>
        public const string PlatformKeyLabelRequired = "Enter a label for the key.";

        /// <summary>A platform key of this provider already has this label.</summary>
        public const string PlatformKeyLabelExists = "A platform key of this provider already has this label.";

        /// <summary>More than the allowed number of models is chosen.</summary>
        public const string ModelsTooMany = "Choose at most 50 models.";

        /// <summary>A model id is not a positive number.</summary>
        public const string ModelIdInvalid = "A chosen model is not valid.";

        /// <summary>The same model is chosen twice.</summary>
        public const string ModelsDuplicate = "A model is chosen more than once.";

        /// <summary>More than the allowed number of new model codes is entered.</summary>
        public const string NewModelCodesTooMany = "Enter at most 20 new model codes.";

        /// <summary>The same new model code is entered twice (letter case is ignored).</summary>
        public const string NewModelCodesDuplicate = "A model code is entered more than once.";

        /// <summary>A chosen model is unknown, inactive or not a model of the key's provider (the procedure refused it).</summary>
        public const string ModelNotAllowedForKey = "A chosen model is not an active model of the provider.";

        /// <summary>The token limit is negative or above the maximum.</summary>
        public const string TokenLimitOutOfRange = "The token limit must be zero or more and at most 1,000,000,000,000.";

        /// <summary>The limit period is not 1 (total) or 2 (monthly).</summary>
        public const string LimitPeriodInvalid = "Select Total or Monthly for the limit period.";

        /// <summary>The procedure refused the token limit or its period.</summary>
        public const string LimitInvalid = "The token limit is not valid.";
    }

    /// <summary>
    /// Log templates written by the AI Keys service. None of them ever carries a key.
    /// </summary>
    public static class AICustomerKeyLogMessages
    {
        /// <summary>Reading the providers failed; the argument is the user.</summary>
        public const string GetProvidersFailed = "Reading the AI providers failed for user {UserId}.";

        /// <summary>Reading the platform keys failed; the argument is the user.</summary>
        public const string GetPlatformKeysFailed = "Reading the AI platform keys failed for user {UserId}.";

        /// <summary>Reading the list of all keys failed; the argument is the user.</summary>
        public const string GetKeyListFailed = "Reading the AI key list failed for user {UserId}.";

        /// <summary>Changing the status of a key failed; the arguments are the key and the user.</summary>
        public const string UpdateKeyStatusFailed = "Changing the status of AI key {KeyId} failed for user {UserId}.";

        /// <summary>Saving a client key failed; the arguments are the account and the user.</summary>
        public const string SaveKeyFailed = "Saving a client key for AI customer {AccountId} failed for user {UserId}.";

        /// <summary>The master key setting is missing or invalid, so a client key was refused; the argument is the user.</summary>
        public const string MasterKeyMissing = "A client key was not saved for user {UserId}: AIAssistantSecurity:MasterKey is missing or not a valid 256-bit Base64 key.";

        /// <summary>Saving a platform key failed; the arguments are the provider and the user.</summary>
        public const string SavePlatformKeyFailed = "Saving a platform key for AI provider {ProviderId} failed for user {UserId}.";

        /// <summary>Editing a key (label, key value, limit and models) failed; the arguments are the key and the user.</summary>
        public const string UpdateKeyFailed = "Editing AI key {KeyId} failed for user {UserId}.";

        /// <summary>A new key value for an existing key was refused because the master key is missing; the argument is the user.</summary>
        public const string KeyEditMasterKeyMissing = "A key value was not replaced for user {UserId}: AIAssistantSecurity:MasterKey is missing or not a valid 256-bit Base64 key.";

        /// <summary>A platform key was not saved because the master key is missing; the argument is the user.</summary>
        public const string PlatformMasterKeyMissing = "A platform key was not saved for user {UserId}: AIAssistantSecurity:MasterKey is missing or not a valid 256-bit Base64 key.";
    }
}
