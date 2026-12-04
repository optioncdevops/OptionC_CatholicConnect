namespace CatholicConnect.Parish.Infrastructure.Models.Output.StorePayment
{
    /// <summary>
    /// The fields every MattMoney partner answer carries (contract v3): statusCode 0 approved, 1 declined, 2 error, and statusMessage (the reason MattMoney gives; logged without card or key data).
    /// </summary>
    public class StoreMattMoneyResult
    {
        /// <summary>Gets or sets the status code.</summary>
        public int StatusCode { get; set; }

        /// <summary>Gets or sets MattMoney's description of the result.</summary>
        public string? StatusMessage { get; set; }
    }

    /// <summary>
    /// The answer of api/CreateCCAccount and api/CreateACHAccount.
    /// </summary>
    public class StoreMattMoneyAccountResult: StoreMattMoneyResult
    {
        /// <summary>Gets or sets the token of the stored account.</summary>
        public string? Token { get; set; }

        /// <summary>Gets or sets the second token.</summary>
        [JsonPropertyName("token_SF")]
        public string? TokenSf { get; set; }
    }

    /// <summary>
    /// The answer of api/CCSale and api/ACHSale.
    /// </summary>
    public class StoreMattMoneyTransactionResult: StoreMattMoneyResult
    {
        /// <summary>Gets or sets MattMoney's transaction reference.</summary>
        [JsonPropertyName("transRefID")]
        public long TransRefId { get; set; }

        /// <summary>Gets or sets MattMoney's Fuze id.</summary>
        [JsonPropertyName("fuzeID")]
        public long FuzeId { get; set; }
    }

    /// <summary>
    /// The keys of a parish for a provider call (script 670, ActionId 1): decrypted for the call only, never returned to a browser or logged.
    /// </summary>
    public class StorePaymentProviderKeyResult
    {
        /// <summary>Gets or sets the parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets MattMoney's organisation id.</summary>
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the Organization Key (null when none or another passphrase).</summary>
        [JsonIgnore]
        public string? OrgKey { get; set; }

        /// <summary>Gets or sets the Application Key (null when none or another passphrase).</summary>
        [JsonIgnore]
        public string? AppKey { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether a card is accepted.</summary>
        public bool IsCardEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether an eCheck is accepted.</summary>
        public bool IsAchEnabled { get; set; }
    }

    /// <summary>
    /// A payment attempt found by its MattMoney reference (script 670).
    /// </summary>
    public class StorePaymentReferenceResult
    {
        /// <summary>Gets or sets the attempt.</summary>
        public int AttemptId { get; set; }

        /// <summary>Gets or sets the parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the stored amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the attempt status.</summary>
        public byte Status { get; set; }
    }

    /// <summary>
    /// What the gateway answers to the storing of a card or a bank account.
    /// </summary>
    public class StorePaymentAccountGatewayResult
    {
        /// <summary>Gets or sets a value indicating whether the account was stored.</summary>
        public bool IsCreated { get; set; }

        /// <summary>Gets or sets the token (empty when not created).</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the second token, or null.</summary>
        public string? TokenSf { get; set; }

        /// <summary>Gets or sets the reason of a refusal (MattMoney's statusMessage or a fixed text).</summary>
        public string? FailedReason { get; set; }
    }

    /// <summary>
    /// What the gateway answers to a charge.
    /// </summary>
    public class StorePaymentChargeGatewayResult
    {
        /// <summary>Gets or sets a value indicating whether the sale was accepted.</summary>
        public bool IsApproved { get; set; }

        /// <summary>Gets or sets a value indicating whether the money is not there yet (a bank debit: the webhook settles it).</summary>
        public bool IsProcessing { get; set; }

        /// <summary>Gets or sets MattMoney's transaction reference, or null.</summary>
        public string? ProviderReference { get; set; }

        /// <summary>Gets or sets MattMoney's fuzeID of the sale (needed to void or refund it), or null.</summary>
        public long? ProviderFuzeId { get; set; }

        /// <summary>Gets or sets the reason of a refusal, or null.</summary>
        public string? FailedReason { get; set; }
    }
}
