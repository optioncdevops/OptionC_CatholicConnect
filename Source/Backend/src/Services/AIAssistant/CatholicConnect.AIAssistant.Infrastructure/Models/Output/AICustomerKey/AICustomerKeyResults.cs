namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AICustomerKey
{
    /// <summary>
    /// One active provider of the provider picker. Mapped by Dapper from QueryText.AIProviderListActive.
    /// </summary>
    public class AIProviderResult
    {
        /// <summary>
        /// Gets or sets the provider identifier (AIAssistant.Provider.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the provider code, for example anthropic.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the display name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind: 1 Anthropic, 2 OpenAI, 3 Gemini, 4 OpenAI compatible.
        /// </summary>
        public int Kind { get; set; }
    }

    /// <summary>
    /// One platform key (bought by OptionC) of the platform key picker: no key value, no reference to the settings entry. Mapped by Dapper from
    /// AIAssistant.usp_ApiCredential_Manage (ActionId 5, no account).
    /// </summary>
    public class AIPlatformKeyResult: AIKeyLimitResult
    {
        /// <summary>
        /// Gets or sets the key identifier (AIAssistant.ApiCredential.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the label of the key.
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the provider of the key.
        /// </summary>
        public int ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the provider name.
        /// </summary>
        public string ProviderName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last four characters of the key; null for a key kept only as a settings entry name.
        /// </summary>
        public string? Last4 { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Active, 2 Invalid, 3 Disabled.
        /// </summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// The outcome of adding a client key: the new key identifier, or a negative AICustomerApiKeyOutcome. Mapped by Dapper from AIAssistant.usp_CustomerKey_Add.
    /// </summary>
    public class AICustomerApiKeySaveResult
    {
        /// <summary>
        /// Gets or sets the new key identifier, or -1 when the account does not exist, -2 when the provider is not active, -3 when a chosen model is invalid or -4 when the token limit is invalid.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the key this one replaced: the customer's previous active (or invalid) key of the SAME provider, which is now Disabled and kept as history; null when nothing was replaced
        /// (the customer's keys of other providers are never touched) and for a platform key.
        /// </summary>
        public int? ReplacedKeyId { get; set; }
    }

    /// <summary>
    /// The negative outcomes of adding a platform key (AIAssistant.usp_ApiCredential_Manage ActionId 7, the Id of an AICustomerApiKeySaveResult).
    /// </summary>
    public static class AIPlatformKeyOutcome
    {
        /// <summary>The provider does not exist or is not active.</summary>
        public const int ProviderInvalid = -1;

        /// <summary>A platform key of this provider already has this label.</summary>
        public const int LabelExists = -2;

        /// <summary>A chosen model is unknown, inactive or not a model of the provider.</summary>
        public const int ModelInvalid = -3;

        /// <summary>The token limit or its period is not valid.</summary>
        public const int LimitInvalid = -4;
    }
    /// <summary>
    /// The negative outcomes of AIAssistant.usp_CustomerKey_Add (the Id of the save result).
    /// </summary>
    public static class AICustomerApiKeyOutcome
    {
        /// <summary>The account does not exist.</summary>
        public const int AccountNotFound = -1;

        /// <summary>The provider does not exist or is not active.</summary>
        public const int ProviderInvalid = -2;

        /// <summary>A chosen model is unknown, inactive or not a model of the provider.</summary>
        public const int ModelInvalid = -3;

        /// <summary>The token limit or its period is not valid.</summary>
        public const int LimitInvalid = -4;
    }

    /// <summary>
    /// The header of a key the service needs before it can edit it: who owns it and what kind of key it is, never the cipher text. Mapped by Dapper from AIAssistant.usp_ApiCredential_Manage (ActionId 9).
    /// </summary>
    public class AIKeyEditTargetResult
    {
        /// <summary>
        /// Gets or sets the key identifier (AIAssistant.ApiCredential.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the AI Customer account of a client key; null for a platform key.
        /// </summary>
        public int? AccountId { get; set; }

        /// <summary>
        /// Gets or sets the provider of the key; it never changes.
        /// </summary>
        public int ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the source: 1 platform key, 2 client key.
        /// </summary>
        public int Source { get; set; }

        /// <summary>
        /// Gets or sets the stored label of the key.
        /// </summary>
        public string Label { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcomes of editing a key (AIAssistant.usp_ApiCredential_Manage ActionId 8, the RowsAffected of the result); 1 means done.
    /// </summary>
    public static class AIKeyUpdateOutcome
    {
        /// <summary>The key does not exist.</summary>
        public const int KeyNotFound = 0;

        /// <summary>A platform key of the same provider already has the label.</summary>
        public const int LabelExists = -2;

        /// <summary>A chosen model is unknown, inactive or not a model of the key's provider.</summary>
        public const int ModelInvalid = -3;

        /// <summary>The token limit or its period is not valid.</summary>
        public const int LimitInvalid = -4;

        /// <summary>The label is blank.</summary>
        public const int LabelInvalid = -5;

        /// <summary>The new key value is incomplete (no cipher text, master key id or last characters).</summary>
        public const int KeyInvalid = -6;
    }
}
