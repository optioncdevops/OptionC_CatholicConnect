namespace CatholicConnect.Payments.Settings
{
    /// <summary>
    /// The settings of the MattMoney connection (section MattMoney, the same names as the Donor service). Used when the payment provider is MattMoney; ReturnUrl and
    /// OrgKeyEncryptionKey are read whatever the provider. AppKey and OrgKeyEncryptionKey are secrets: they come from the user secrets in Development and from the environment
    /// elsewhere; every committed file holds an empty value.
    /// </summary>
    public class MattMoneyGatewaySetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "MattMoney";

        /// <summary>The partner call that opens the hosted page (contract 1 of the Donor MattMoney phase).</summary>
        public const string AccessTokenPath = "api/MMPayment/MMAccessToken";

        /// <summary>Gets or sets the MattMoney PaymentGateway host, absolute (https; http only for a loopback test host).</summary>
        public string BaseUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the AppKey of the Parish product at MattMoney (secret).</summary>
        public string AppKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the passphrase the merchant keys are encrypted with in SQL Server, at least 32 characters (secret).</summary>
        public string OrgKeyEncryptionKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the absolute address of the app's payment return page (the RedirectUrl, allow-listed by MattMoney).</summary>
        public string ReturnUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the timeout of one MattMoney call, in seconds (30 by default).</summary>
        public int TimeoutSeconds { get; set; } = 30;
    }
}
