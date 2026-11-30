namespace CatholicConnect.Payments.Models
{
    /// <summary>
    /// The status scale of a payment event of the provider (the callback field paymentStatusId): 0 New, 1 Processing, 2 Rejected, 3 Funded, 4 Cancelled, 5 Reversal, 6 Disputed,
    /// 7 Pending.
    /// </summary>
    public enum PaymentGatewayStatus
    {
        /// <summary>The payment exists and nothing has happened.</summary>
        New = 0,

        /// <summary>The payment is being processed.</summary>
        Processing = 1,

        /// <summary>The payment was declined.</summary>
        Rejected = 2,

        /// <summary>The money arrived.</summary>
        Funded = 3,

        /// <summary>The payer left the page or the payment was voided.</summary>
        Cancelled = 4,

        /// <summary>The money was returned (a refund or a reversal).</summary>
        Reversal = 5,

        /// <summary>The payment is disputed (a chargeback).</summary>
        Disputed = 6,

        /// <summary>The payment is waiting for the provider.</summary>
        Pending = 7
    }

    /// <summary>
    /// How a checkout start ended.
    /// </summary>
    public enum PaymentCheckoutOutcome
    {
        /// <summary>The provider opened a hosted page.</summary>
        Opened = 1,

        /// <summary>The provider refused the call (a result code other than accepted, or an answer without a usable page).</summary>
        Refused = 2,

        /// <summary>The provider could not be reached or answered an HTTP error.</summary>
        Unavailable = 3
    }

    /// <summary>
    /// How a refund call ended.
    /// </summary>
    public enum PaymentRefundOutcome
    {
        /// <summary>The provider accepted and made the refund.</summary>
        Done = 1,

        /// <summary>The provider declined the refund (window passed, funds not settled).</summary>
        Declined = 2,

        /// <summary>The provider could not be reached or answered an error: the refund may be sent again.</summary>
        Unavailable = 3,

        /// <summary>The gateway has no refund call: the refund is made by hand in the provider's admin.</summary>
        Unsupported = 4
    }

    /// <summary>
    /// How a status inquiry ended.
    /// </summary>
    public enum PaymentStatusOutcome
    {
        /// <summary>The provider answered the status of the payment.</summary>
        Known = 1,

        /// <summary>The provider has no answer for the payment (or the gateway has no status inquiry).</summary>
        Unknown = 2,

        /// <summary>The provider could not be reached.</summary>
        Unavailable = 3
    }
}
