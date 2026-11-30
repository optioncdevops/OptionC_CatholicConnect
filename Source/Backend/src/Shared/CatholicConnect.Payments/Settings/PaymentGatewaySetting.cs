namespace CatholicConnect.Payments.Settings
{
    /// <summary>
    /// The settings of the payment gateway of a service (the Parish service binds the section "StorePayment"): which implementation is registered, the HMAC-SHA256 key of the
    /// provider's callbacks and the controls of the fake gateway. The callback secret is never committed: it comes from the user secrets in Development and from the environment
    /// elsewhere; a committed file holds only the Provider and the fake controls, never a secret value.
    /// </summary>
    public class PaymentGatewaySetting
    {
        /// <summary>The value of Provider that selects <see cref="FakePaymentGateway"/> (tests, e2e and Development: no provider call and no real money).</summary>
        public const string FakeProvider = "Fake";

        /// <summary>The value of Provider that selects <see cref="MattMoneyPaymentGateway"/>.</summary>
        public const string MattMoneyProvider = "MattMoney";

        /// <summary>Gets or sets the provider whose implementation is registered: Fake (the default) or MattMoney.</summary>
        public string Provider { get; set; } = FakeProvider;

        /// <summary>Gets or sets the HMAC-SHA256 key of the provider's callbacks and returns, at least 32 characters (user secrets or environment only).</summary>
        public string CallbackSecret { get; set; } = string.Empty;

        /// <summary>Gets or sets the controls of the fake gateway.</summary>
        public FakeGatewaySetting Fake { get; set; } = new();
    }

    /// <summary>
    /// The controls of <see cref="FakePaymentGateway"/> (section StorePayment:Fake): what the fake answers to each call. They are read when the API starts, so an end-to-end run
    /// that needs another answer starts the API with the environment variable of the key (for example StorePayment__Fake__RefundOutcome).
    /// </summary>
    public class FakeGatewaySetting
    {
        /// <summary>The start answers with a hosted page.</summary>
        public const string StartOk = "Ok";

        /// <summary>The start is refused by the provider (a start failure, answered 503 by the API).</summary>
        public const string StartRefused = "Refused";

        /// <summary>The start finds the provider unavailable (a start failure, answered 503 by the API).</summary>
        public const string StartUnavailable = "Unavailable";

        /// <summary>The refund is accepted and done.</summary>
        public const string RefundDone = "Done";

        /// <summary>The refund is declined by the provider (it becomes Manual Pending).</summary>
        public const string RefundDeclined = "Declined";

        /// <summary>The refund finds the provider unavailable (it is sent again by the job with a back-off).</summary>
        public const string RefundUnavailable = "Unavailable";

        /// <summary>The gateway has no refund call (every refund is Manual Pending).</summary>
        public const string RefundNone = "None";

        /// <summary>The status inquiry has no answer for the payment.</summary>
        public const string StatusUnknown = "Unknown";

        /// <summary>The status inquiry answers Processing.</summary>
        public const string StatusProcessing = "Processing";

        /// <summary>The status inquiry answers Funded.</summary>
        public const string StatusFunded = "Funded";

        /// <summary>The status inquiry answers Rejected.</summary>
        public const string StatusRejected = "Rejected";

        /// <summary>Gets or sets the answer of every checkout start: Ok (the default), Refused or Unavailable.</summary>
        public string StartOutcome { get; set; } = StartOk;

        /// <summary>Gets or sets the answer of every refund: Done (the default), Declined, Unavailable or None (no refund call).</summary>
        public string RefundOutcome { get; set; } = RefundDone;

        /// <summary>Gets or sets the answer of every status inquiry: Unknown, Processing, Funded or Rejected; the default Unknown also means the gateway has no status inquiry.</summary>
        public string StatusOutcome { get; set; } = StatusUnknown;

        /// <summary>Gets or sets the address of the fake hosted page the start answers (no provider is called; the page does not exist).</summary>
        public string HostedPageUrl { get; set; } = "https://fake-gateway.invalid/hosted";
    }
}
