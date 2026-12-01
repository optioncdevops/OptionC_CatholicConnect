namespace CatholicConnect.Donor.Infrastructure.Models.Output.Payment
{
    /// <summary>
    /// The fields every MattMoney partner answer carries (contract v3): statusCode 0 approved, 1 declined, 2 error, and statusMessage (the
    /// reason MattMoney gives; stored as the failed reason, logged without card or key data).
    /// </summary>
    public class MattMoneyResult
    {
        /// <summary>Gets or sets the status code.</summary>
        public int StatusCode { get; set; }

        /// <summary>Gets or sets MattMoney's description of the result.</summary>
        public string? StatusMessage { get; set; }
    }

    /// <summary>
    /// The answer of api/CreateCCAccount and api/CreateACHAccount: the tokens of the stored account.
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
    /// The answer of a sale, a void or a refund: MattMoney's references of the transaction.
    /// </summary>
    public class MattMoneyTransactionResult: MattMoneyResult
    {
        /// <summary>Gets or sets the transaction reference (kept to void or refund and to match webhooks).</summary>
        [JsonPropertyName("transRefID")]
        public long TransRefId { get; set; }

        /// <summary>Gets or sets the secondary transaction identifier (needed to void or refund).</summary>
        [JsonPropertyName("fuzeID")]
        public long FuzeId { get; set; }
    }
}
