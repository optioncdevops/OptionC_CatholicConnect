namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The settings of the payment gateway of the Donor service (section PaymentGateway). Provider picks the IPaymentGateway implementation at
    /// start-up when MattMoney:Enabled is false (only Stub); Stub configures the stub; WebhookPathKey is the secret key (query string ?key=) of the webhook
    /// URL set on the MattMoney product (MattMoney's webhooks are not signed, contract v3 section 4). The key is never committed: it comes from the
    /// user-secrets of the Donor API in Development and from the environment elsewhere; with an empty or short key every webhook is refused.
    /// </summary>
    public class PaymentGatewaySetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "PaymentGateway";

        /// <summary>The value of Provider that selects StubPaymentGateway.</summary>
        public const string StubProvider = "Stub";

        /// <summary>Gets or sets the provider whose implementation is registered when MattMoney is off (Stub).</summary>
        public string Provider { get; set; } = StubProvider;

        /// <summary>Gets or sets the settings of the stub gateway.</summary>
        public PaymentGatewayStubSetting Stub { get; set; } = new();

        /// <summary>Gets or sets the secret key of the webhook URL, sent as its query string ?key=, at least 32 characters (user-secrets or environment only, never a committed file).</summary>
        public string WebhookPathKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The settings of StubPaymentGateway (section PaymentGateway:Stub): whether organisations can take payments and what every payment answers.
    /// </summary>
    public class PaymentGatewayStubSetting
    {
        /// <summary>The value of Outcome that makes every payment Rejected; any other value answers Funded.</summary>
        public const string RejectedOutcome = "Rejected";

        /// <summary>Gets or sets a value indicating whether every organisation can take payments (IPaymentGateway.CanPay); true by default.</summary>
        public bool Ready { get; set; } = true;

        /// <summary>Gets or sets the answer of every payment: Funded (the default) or Rejected.</summary>
        public string Outcome { get; set; } = "Funded";
    }
}
