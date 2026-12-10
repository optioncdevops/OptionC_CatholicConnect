namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AICustomerKey
{
    /// <summary>
    /// The token limit and the models a key input may carry, declared once for the client key, the platform key and the key edit: an optional token limit (null or 0 means no limit), its
    /// period, the existing models the key was bought for and the model codes that do not exist yet (each is created as an active model of the provider in the same transaction). The signed-in
    /// staff user is never a value of the request.
    /// </summary>
    public class AIKeyLimitModelDTO
    {
        /// <summary>
        /// Gets or sets the token limit of the key in tokens; null or 0 means no limit, at most 1,000,000,000,000.
        /// </summary>
        public long? TokenLimit { get; set; }

        /// <summary>
        /// Gets or sets how the limit counts: 1 Total (one time) or 2 Monthly (refilled each month); null with a limit means Total, ignored without a limit.
        /// </summary>
        public int? LimitPeriod { get; set; }

        /// <summary>
        /// Gets or sets the existing models of the provider the key was bought for (at most 50); null or empty with no new model codes means every active model of the provider.
        /// </summary>
        public int[]? ModelIds { get; set; }

        /// <summary>
        /// Gets or sets the model codes to add to the key (at most 20, each trimmed, distinct without regard to case, the same pattern as the model code of the AI Providers page, at most 100 characters); a code that does not exist yet for the key's provider is created automatically as an active Medium model whose display name is the code, a code that exists is reused, and every one is linked to the key together with ModelIds (ModelIds and NewModelCodes together at most 50). Null or empty means none.
        /// </summary>
        public string[]? NewModelCodes { get; set; }
    }

    /// <summary>
    /// The columns every client key input names: the AI Customer account, the provider and the label, with the token limit and models of the key.
    /// </summary>
    public class AICustomerApiKeyBaseDTO: AIKeyLimitModelDTO
    {
        /// <summary>
        /// Gets or sets the AI Customer account the key belongs to (AIAssistant.TenantAiAccount.Id).
        /// </summary>
        public int AccountId { get; set; }

        /// <summary>
        /// Gets or sets the provider of the key (AIAssistant.Provider.Id); it must be an active provider.
        /// </summary>
        public int ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the label of the key; empty or null means the default label "Client key".
        /// </summary>
        public string? Label { get; set; }
    }

    /// <summary>
    /// Input DTO to add the client key of an AI Customer. Bound from the JSON body of AICustomerKeyController.SaveAICustomerKey. The plain key travels only in this
    /// request: it is never logged, never returned, never stored; the service encrypts it first. The staff user who adds it is the signed-in user, never a value of the request.
    /// </summary>
    public class AICustomerApiKeyDTO: AICustomerApiKeyBaseDTO
    {
        /// <summary>
        /// Gets or sets the plain API key given by the customer (required, trimmed, at most 500 characters, no whitespace or control characters inside).
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// What the repository stores for a new client key: the key as cipher text, which master key encrypted it and its last four characters. Built by the service; the plain key
    /// is not part of it.
    /// </summary>
    public class AICustomerApiKeyStoreDTO: AICustomerApiKeyBaseDTO
    {
        /// <summary>
        /// Gets or sets the key as AES-GCM cipher text (nonce, tag and data).
        /// </summary>
        public byte[] CipherText { get; set; } = [];

        /// <summary>
        /// Gets or sets the identifier of the master key that encrypted it, for a later rotation.
        /// </summary>
        public string MasterKeyId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last four characters of the key, for recognition on the page.
        /// </summary>
        public string Last4 { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to add a PLATFORM key (the key OptionC buys, shared by customers). Bound from the JSON body of AICustomerKeyController.AddAIPlatformKey. The plain key is encrypted by the service and is
    /// never returned, logged or stored in plain text; the creator is the signed-in staff user.
    /// </summary>
    public class AIPlatformKeyDTO: AIKeyLimitModelDTO
    {
        /// <summary>
        /// Gets or sets the provider the key belongs to (AIAssistant.Provider.Id); it must be active.
        /// </summary>
        public int ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the label staff recognise the key by (at most 100 characters); it is unique among the platform keys of one provider.
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the plain API key, 8 to 512 characters with no white space or control character. Used once, to encrypt it; the service never keeps it.
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// What the repository stores for a platform key: the provider, the label, the cipher text, the master key identifier and the last four characters. The plain key never reaches the repository.
    /// </summary>
    public class AIPlatformKeyStoreDTO: AIKeyLimitModelDTO
    {
        /// <summary>
        /// Gets or sets the provider the key belongs to.
        /// </summary>
        public int ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the label of the key.
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the raw bytes of nonce, authentication tag and cipher text.
        /// </summary>
        public byte[] CipherText { get; set; } = [];

        /// <summary>
        /// Gets or sets the identifier of the master key that encrypted the value.
        /// </summary>
        public string MasterKeyId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last four characters of the key, shown to staff to recognise it.
        /// </summary>
        public string Last4 { get; set; } = string.Empty;
    }

    /// <summary>
    /// The size bounds of a platform key input.
    /// </summary>
    public static class AIPlatformKeyLimits
    {
        /// <summary>The shortest platform key accepted.</summary>
        public const int ApiKeyMinLength = 8;

        /// <summary>The longest platform key accepted.</summary>
        public const int ApiKeyMaxLength = 512;

        /// <summary>The longest label (AIAssistant.ApiCredential.Label).</summary>
        public const int LabelMaxLength = 100;
    }
    /// <summary>
    /// The limits of the token limit and the models a key carries: the largest limit, the two periods and the most models one key may name.
    /// </summary>
    public static class AIKeyLimits
    {
        /// <summary>The largest token limit of one key (one million million tokens).</summary>
        public const long TokenLimitMax = 1_000_000_000_000;

        /// <summary>The limit counts once and is never refilled.</summary>
        public const int PeriodTotal = 1;

        /// <summary>The limit is refilled each month (UTC).</summary>
        public const int PeriodMonthly = 2;

        /// <summary>The most models one key may name: the chosen model ids and the new model codes together.</summary>
        public const int MaxModelsPerKey = 50;

        /// <summary>The most new model codes one request may carry.</summary>
        public const int MaxNewModelCodes = 20;
    }

    /// <summary>
    /// The column lengths and rules of AIAssistant.ApiCredential that the key validator refuses and the repository sizes its parameters with.
    /// </summary>
    public static class AICustomerApiKeyLimits
    {
        /// <summary>The shortest key accepted (shorter than any real provider key; keeps the last four characters from being most of the key).</summary>
        public const int ApiKeyMinLength = 8;

        /// <summary>The longest key accepted.</summary>
        public const int ApiKeyMaxLength = 500;

        /// <summary>The longest label (AIAssistant.ApiCredential.Label).</summary>
        public const int LabelMaxLength = 100;

        /// <summary>The longest master key identifier (AIAssistant.ApiCredential.MasterKeyId).</summary>
        public const int MasterKeyIdMaxLength = 50;

        /// <summary>How many trailing characters of the key are kept for recognition (AIAssistant.ApiCredential.Last4 holds up to 8).</summary>
        public const int Last4Length = 4;

        /// <summary>The label used when the request has none.</summary>
        public const string DefaultLabel = "Client key";
    }
}
