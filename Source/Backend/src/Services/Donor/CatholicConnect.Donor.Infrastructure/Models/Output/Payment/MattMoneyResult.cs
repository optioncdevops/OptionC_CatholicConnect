namespace CatholicConnect.Donor.Infrastructure.Models.Output.Payment
{
    /// <summary>
    /// The fields every MattMoney answer carries: ResultCode 0 success, 1 declined or refused, 2 error, and ResultDetail (a message for the logs,
    /// never shown verbatim).
    /// </summary>
    public class MattMoneyResult
    {
        /// <summary>Gets or sets the result code.</summary>
        public int ResultCode { get; set; }

        /// <summary>Gets or sets the detail for the logs.</summary>
        public string? ResultDetail { get; set; }
    }

    /// <summary>
    /// The answer of MMAccessToken (contract 1): the single-use token and the hosted page that carries it in its fragment.
    /// </summary>
    public class MattMoneyAccessTokenResult: MattMoneyResult
    {
        /// <summary>Gets or sets the opaque token (never logged or stored).</summary>
        public string? AccessToken { get; set; }

        /// <summary>Gets or sets the hosted page ({MattMoney frontend}/profile#{AccessToken}).</summary>
        public string? ProfileUrl { get; set; }

        /// <summary>Gets or sets when the token expires.</summary>
        public DateTime? ExpiresOn { get; set; }
    }

    /// <summary>
    /// The answer of MMAutoPayment (contract 3).
    /// </summary>
    public class MattMoneyAutoPaymentResult: MattMoneyResult
    {
        /// <summary>Gets or sets our donation id, as sent.</summary>
        public int PaymentId { get; set; }

        /// <summary>Gets or sets MattMoney's transaction reference (TransRefID).</summary>
        public string? RefId { get; set; }

        /// <summary>Gets or sets the processor id (not stored).</summary>
        public string? FuzeId { get; set; }

        /// <summary>Gets or sets the account type: 4 card, 5 eCheck.</summary>
        public int? AccountType { get; set; }

        /// <summary>Gets or sets the payment status (contract 5).</summary>
        public int PaymentStatus { get; set; }

        /// <summary>Gets or sets the charged amount.</summary>
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// The answer of MMUpdateOrgDetails (contract 6): MattMoney's id of the organisation and its OrgKey, returned once.
    /// </summary>
    public class MattMoneyOrganizationResult: MattMoneyResult
    {
        /// <summary>Gets or sets MattMoney's id of the organisation.</summary>
        public int MMOrganizationId { get; set; }

        /// <summary>Gets or sets the OrgKey (stored encrypted; never logged).</summary>
        public string? OrgKey { get; set; }
    }
}
