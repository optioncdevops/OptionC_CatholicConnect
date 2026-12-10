namespace CatholicConnect.Payments.Settings
{
    /// <summary>
    /// The settings of the MattMoney connection (section MattMoney, the same names as the Donor service). Used when the payment provider is MattMoney; ReturnUrl and
    /// OrgKeyEncryptionKey are read whatever the provider. AppKey is a secret (user secrets in Development, the environment elsewhere; every committed file holds an empty value).
    /// OrgKeyEncryptionKey falls back to the built-in DefaultOrgKeyPassphrase when it is empty.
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

        /// <summary>
        /// The built-in passphrase of the Parish store payment keys (owner decision 2026-12-09, as MattMoney keeps its own key in code), used when OrgKeyEncryptionKey is empty. It is
        /// not the passphrase of the organisation keys of the Event and ParishAcutis APIs: the two systems keep their keys apart. Changing it makes every stored key unreadable until
        /// the parish enters its keys again.
        /// </summary>
        public const string DefaultOrgKeyPassphrase = "5KKBssEDvteozAFBaPAqLnvWV2bKie26vxP8CtB2";

        /// <summary>Gets or sets the passphrase the merchant keys are encrypted with in SQL Server, 32 to 128 characters; empty (not set) uses DefaultOrgKeyPassphrase.</summary>
        public string OrgKeyEncryptionKey { get; set => field = string.IsNullOrWhiteSpace(value) ? DefaultOrgKeyPassphrase : value.Trim(); } = DefaultOrgKeyPassphrase;

        /// <summary>Gets or sets the absolute address of the app's payment return page (the RedirectUrl, allow-listed by MattMoney).</summary>
        public string ReturnUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the timeout of one MattMoney call, in seconds (30 by default).</summary>
        public int TimeoutSeconds { get; set; } = 30;
    }
}
