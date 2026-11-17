namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The settings of the payment gateway of the Donor service (section PaymentGateway, PHASE.md 2.1). Provider picks the IPaymentGateway
    /// implementation at start-up (only Stub exists until the MattMoney step); Stub configures the stub; CallbackSecret is the HMAC-SHA256 key of
    /// the provider's callbacks. The secret is never committed: it comes from the user-secrets of the Donor API in Development and from the
    /// environment elsewhere; the committed files hold an empty value, with which every callback is refused.
    /// </summary>
    public class PaymentGatewaySetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "PaymentGateway";

        /// <summary>The value of Provider that selects StubPaymentGateway.</summary>
        public const string StubProvider = "Stub";

        /// <summary>The shortest callback secret accepted; a shorter or empty secret refuses every callback.</summary>
        public const int CallbackSecretMinLength = 32;

        /// <summary>Gets or sets the provider whose implementation is registered (Stub).</summary>
        public string Provider { get; set; } = StubProvider;

        /// <summary>Gets or sets the settings of the stub gateway.</summary>
        public PaymentGatewayStubSetting Stub { get; set; } = new();

        /// <summary>Gets or sets the HMAC-SHA256 key of the callbacks (user-secrets or environment only, never a committed file).</summary>
        public string CallbackSecret { get; set; } = string.Empty;
    }

    /// <summary>
    /// The settings of StubPaymentGateway (section PaymentGateway:Stub): whether organisations can take payments and what every payment answers.
    /// </summary>
    public class PaymentGatewayStubSetting
    {
        /// <summary>The value of Outcome that makes every payment Rejected; any other value answers Funded.</summary>
        public const string RejectedOutcome = "Rejected";

        /// <summary>Gets or sets a value indicating whether every organisation and donor can pay (IPaymentGateway.CanPay); true by default.</summary>
        public bool Ready { get; set; } = true;

        /// <summary>Gets or sets the answer of every payment: Funded (the default) or Rejected.</summary>
        public string Outcome { get; set; } = "Funded";
    }
}
