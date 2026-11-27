namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The settings of the MattMoney payment gateway of the Donor service (section MattMoney, phase 9, contract .claude/phases/Donor/phase-9-mattmoney
    /// CONTRACT.md). Enabled picks MattMoneyPaymentGateway at start-up instead of the stub; then BaseUrl, AppKey, PlatformKey, OrgKeyEncryptionKey,
    /// ReturnUrl and PaymentGateway:CallbackSecret must be set or the API refuses to start. AppKey, PlatformKey and OrgKeyEncryptionKey are secrets:
    /// they come from the user-secrets of the Donor API in Development and from the environment elsewhere; every committed file holds an empty value.
    /// </summary>
    public class MattMoneySetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "MattMoney";

        /// <summary>The partner call that opens the hosted page (contract 1).</summary>
        public const string AccessTokenPath = "api/MMPayment/MMAccessToken";

        /// <summary>The partner call that charges the saved account (contract 3).</summary>
        public const string AutoPaymentPath = "api/MMAutoPayment";

        /// <summary>The partner call that registers an organisation (contract 6).</summary>
        public const string UpdateOrgDetailsPath = "api/MMUpdateOrgDetails";

        /// <summary>The header that carries the platform key on MMUpdateOrgDetails (contract 6).</summary>
        public const string PlatformKeyHeader = "X-MattMoney-Platform-Key";

        /// <summary>The shortest OrgKey encryption passphrase accepted.</summary>
        public const int EncryptionKeyMinLength = 32;

        /// <summary>Gets or sets a value indicating whether MattMoney is the payment gateway (false: the stub of PaymentGateway:Stub).</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets or sets the MattMoney PaymentGateway host, absolute (https; http only for a loopback test host).</summary>
        public string BaseUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the AppKey of the "Catholic Connect Donor" product (secret).</summary>
        public string AppKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the platform key of the product, sent only on MMUpdateOrgDetails (secret).</summary>
        public string PlatformKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the passphrase the OrgKeys are encrypted with in SQL Server, at least 32 characters (secret; keep it in the vault).</summary>
        public string OrgKeyEncryptionKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the absolute address of the donor app's return page (RedirectUrl, allow-listed by MattMoney), for example https://donor.example.org/payment-return.</summary>
        public string ReturnUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the timeout of one MattMoney call, in seconds (30 by default).</summary>
        public int TimeoutSeconds { get; set; } = 30;
    }
}
