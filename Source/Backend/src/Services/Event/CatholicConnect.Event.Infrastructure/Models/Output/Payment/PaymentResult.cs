namespace CatholicConnect.Event.Infrastructure.Models.Output.Payment
{
    /// <summary>
    /// The MattMoney keys of an organisation (dbo.usp_OrganizationPayment_Manage ActionId 1; entered in the Acutis portal): read for every partner call, never sent to the
    /// browser and never logged.
    /// </summary>
    public class PaymentOrganizationKeyResult
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the decrypted OrgKey, or null when it cannot be decrypted with the configured passphrase.</summary>
        public string? OrgKey { get; set; }

        /// <summary>Gets or sets the decrypted AppKey of the organisation's product, or null when none is stored.</summary>
        public string? AppKey { get; set; }

        /// <summary>Gets or sets a value indicating whether a key is stored.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes cards.</summary>
        public bool IsCardEnabled { get; set; }
    }

    /// <summary>
    /// The fields every MattMoney partner answer carries: statusCode 0 approved, 1 declined, 2 error, and statusMessage (logged without card or key data).
    /// </summary>
    public class MattMoneyResult
    {
        /// <summary>Gets or sets the status code.</summary>
        public int StatusCode { get; set; }

        /// <summary>Gets or sets MattMoney's description of the result.</summary>
        public string? StatusMessage { get; set; }
    }

    /// <summary>
    /// The answer of api/CreateCCAccount: the tokens of the tokenised card.
    /// </summary>
    public class MattMoneyAccountResult: MattMoneyResult
    {
        /// <summary>Gets or sets the account token.</summary>
        public string? Token { get; set; }

        /// <summary>Gets or sets the secondary token (may be empty).</summary>
        [JsonPropertyName("token_SF")]
        public string? TokenSf { get; set; }
    }

    /// <summary>
    /// The answer of api/CCSale: MattMoney's reference of the transaction.
    /// </summary>
    public class MattMoneyTransactionResult: MattMoneyResult
    {
        /// <summary>Gets or sets the transaction reference.</summary>
        [JsonPropertyName("transRefID")]
        public long TransRefId { get; set; }

        /// <summary>Gets or sets the secondary transaction identifier.</summary>
        [JsonPropertyName("fuzeID")]
        public long FuzeId { get; set; }
    }

    /// <summary>
    /// The outcomes of a card charge at the provider.
    /// </summary>
    public enum CardChargeStatus
    {
        /// <summary>The card was charged.</summary>
        Approved = 1,

        /// <summary>The provider refused the card or the sale.</summary>
        Declined = 2,

        /// <summary>The organisation has no active card key.</summary>
        NotAccepted = 3,

        /// <summary>The provider could not be reached or gave no usable answer.</summary>
        Unavailable = 4
    }

    /// <summary>
    /// The answer of IPaymentGateway.ChargeCardAsync: the outcome and the provider's reference and reason (never card data).
    /// </summary>
    public class CardChargeResult
    {
        /// <summary>Gets or sets the outcome.</summary>
        public CardChargeStatus Status { get; set; }

        /// <summary>Gets or sets the provider's reference of an approved sale, or null.</summary>
        public string? ProviderReference { get; set; }

        /// <summary>Gets or sets the provider's reason text, or null; stored as the result details.</summary>
        public string? Details { get; set; }
    }
}
