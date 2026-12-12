namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AICustomerKey
{
    /// <summary>
    /// Query DTO of the list of all API keys (platform and client). Bound from the query string of AICustomerKeyController.GetAIKeyList. The search text is a prefix of the key label or of the
    /// account name. Sort columns: CreatedAt (default, newest first), Label, AccountName, ProviderName, Status and LastValidatedOn.
    /// </summary>
    public class AIKeyQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the AI Customer account filter; null for every account and the platform keys.
        /// </summary>
        public int? AccountId { get; set; }

        /// <summary>
        /// Gets or sets the provider filter; null for every provider.
        /// </summary>
        public int? ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the source filter: 1 platform key, 2 client key; null for both.
        /// </summary>
        public int? Source { get; set; }

        /// <summary>
        /// Gets or sets the status filter: 1 Active, 2 Invalid, 3 Disabled; null for all.
        /// </summary>
        public int? Status { get; set; }
    }

    /// <summary>
    /// Input DTO to enable or disable a key. Bound from the JSON body of AICustomerKeyController.UpdateAIKeyStatus. Staff may set only 1 Active or 3 Disabled: 2 Invalid is set by a
    /// connection test. The updater is the signed-in staff user, never a value of the request.
    /// </summary>
    public class AIKeyStatusDTO
    {
        /// <summary>
        /// Gets or sets the key identifier (AIAssistant.ApiCredential.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the new status: 1 Active or 3 Disabled.
        /// </summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// The statuses of an API key (the Status column of AIAssistant.ApiCredential) and the sources of a key.
    /// </summary>
    public static class AIKeyStatus
    {
        /// <summary>The key may be used.</summary>
        public const int Active = 1;

        /// <summary>The last connection test failed; only a test sets this status.</summary>
        public const int Invalid = 2;

        /// <summary>Staff disabled the key.</summary>
        public const int Disabled = 3;

        /// <summary>The key source: a platform key, bought by OptionC.</summary>
        public const int PlatformSource = 1;

        /// <summary>The key source: a client key, given by a customer.</summary>
        public const int ClientSource = 2;

        /// <summary>The sort columns of the key list (the whitelist of AIAssistant.usp_ApiCredential_Manage ActionId 6).</summary>
        public static readonly IReadOnlyCollection<string> ListSortColumns = ["CreatedAt", "Label", "AccountName", "ProviderName", "Status", "LastValidatedOn"];
    }

    /// <summary>
    /// The columns every key edit names: the key, the label (null keeps the stored one) and, with them, the token limit and models.
    /// </summary>
    public class AIKeyEditBaseDTO: AIKeyLimitModelDTO
    {
        /// <summary>
        /// Gets or sets the key identifier (AIAssistant.ApiCredential.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the label of the key (at most 100 characters); null keeps the stored label. A platform key needs a label (blank is refused) that is unique among the platform keys of its provider;
        /// a client key with a blank label gets the default label "Client key", as when it is added.
        /// </summary>
        public string? Label { get; set; }
    }

    /// <summary>
    /// Input DTO to edit an existing key (platform or client): the label, optionally a new key value, the token limit and the models. Bound from the JSON body of AICustomerKeyController.UpdateAIKey.
    /// The limit and the models are a full replacement: a null or 0 limit removes the limit, and no models (and no new model codes) means every active model of the provider. The label and the key value
    /// are optional: a null label keeps the stored one and a null or blank key value keeps the stored key. The provider, the customer account and the source (platform or client) of a key never change.
    /// The plain key travels only in this request: it is never logged, never returned, never stored; the service encrypts it first. The updater is the signed-in staff user.
    /// </summary>
    public class AIKeyUpdateDTO: AIKeyEditBaseDTO
    {
        /// <summary>
        /// Gets or sets the new plain API key (8 to 500 characters for a client key, 8 to 512 for a platform key, no whitespace or control character inside); null or blank keeps the stored key. Used once, to
        /// encrypt it; the service never keeps it.
        /// </summary>
        public string? ApiKey { get; set; }
    }

    /// <summary>
    /// What the repository stores for a key edit: the same limit and model fields, the label (null keeps it) and, when the key value is replaced, the new cipher text with its master key id and last
    /// four characters (all three null keeps the stored key). Built by the service; the plain key is not part of it.
    /// </summary>
    public class AIKeyUpdateStoreDTO: AIKeyEditBaseDTO
    {
        /// <summary>
        /// Gets or sets the new key as AES-GCM cipher text (nonce, tag and data); null keeps the stored key.
        /// </summary>
        public byte[]? CipherText { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the master key that encrypted the new key; null when the key is kept.
        /// </summary>
        public string? MasterKeyId { get; set; }

        /// <summary>
        /// Gets or sets the last four characters of the new key; null when the key is kept.
        /// </summary>
        public string? Last4 { get; set; }
    }
}
