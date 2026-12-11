namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AICustomerKey
{
    /// <summary>
    /// One API key of the list of all keys: no key value, no cipher text, no master key id and no reference to the settings entry, only the last four characters for recognition.
    /// Mapped by Dapper from AIAssistant.usp_ApiCredential_Manage (ActionId 6).
    /// </summary>
    public class AIKeyItemResult: AIKeyLimitResult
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
        /// Gets or sets the name of the customer of a client key: the parish name, or the diocese name for a diocese account; null for a platform key.
        /// </summary>
        public string? AccountName { get; set; }

        /// <summary>
        /// Gets or sets the provider of the key.
        /// </summary>
        public int ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the provider name.
        /// </summary>
        public string ProviderName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the source: 1 platform key, 2 client key.
        /// </summary>
        public int Source { get; set; }

        /// <summary>
        /// Gets or sets the label of the key.
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last four characters of the key.
        /// </summary>
        public string? Last4 { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Active, 2 Invalid, 3 Disabled.
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets when a connection test last proved the key (UTC); null when never tested.
        /// </summary>
        public DateTime? LastValidatedOn { get; set; }

        /// <summary>
        /// Gets or sets when the key expires (UTC); null for no expiry.
        /// </summary>
        public DateTime? ExpiresOn { get; set; }

        /// <summary>
        /// Gets or sets when the key was added (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}
