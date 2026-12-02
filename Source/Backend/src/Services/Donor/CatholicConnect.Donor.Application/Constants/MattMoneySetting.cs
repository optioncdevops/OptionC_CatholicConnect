namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The settings of the MattMoney payment gateway of the Donor service (section MattMoney, phase 9 contract v3: MattMoney's partner token API,
    /// .claude/phases/Donor/phase-9-mattmoney/CONTRACT.md). Enabled picks MattMoneyPaymentGateway at start-up instead of the stub; then BaseUrl,
    /// OrgKeyEncryptionKey and PaymentGateway:WebhookPathKey must be set or the API refuses to start. The OrgKey and the AppKey are per organisation
    /// (an AppKey belongs to one MattMoney organisation's product) and are entered on Payment Settings. OrgKeyEncryptionKey is a secret: it comes
    /// from the user-secrets of the Donor API in Development and from the environment elsewhere; every committed file holds an empty value.
    /// </summary>
    public class MattMoneySetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "MattMoney";

        /// <summary>The call that stores a card and answers its token (POST api/CreateCCAccount).</summary>
        public const string CreateCardAccountPath = "api/CreateCCAccount";

        /// <summary>The call that stores a bank account and answers its token (POST api/CreateACHAccount).</summary>
        public const string CreateBankAccountPath = "api/CreateACHAccount";

        /// <summary>The call that charges a stored card (POST api/CCSale).</summary>
        public const string CardSalePath = "api/CCSale";

        /// <summary>The call that debits a stored bank account (POST api/ACHSale).</summary>
        public const string BankSalePath = "api/ACHSale";

        /// <summary>The call that cancels a card charge before it settles (POST api/CCVoid).</summary>
        public const string CardVoidPath = "api/CCVoid";

        /// <summary>The call that cancels a bank debit before it settles (POST api/ACHVoid).</summary>
        public const string BankVoidPath = "api/ACHVoid";

        /// <summary>The call that refunds a settled card charge (POST api/CCRefund).</summary>
        public const string CardRefundPath = "api/CCRefund";

        /// <summary>The call that refunds a settled bank debit (POST api/ACHRefund).</summary>
        public const string BankRefundPath = "api/ACHRefund";

        /// <summary>The call that checks an OrgKey and the processor without moving money (POST api/FuzeHealthCheck).</summary>
        public const string HealthCheckPath = "api/FuzeHealthCheck";

        /// <summary>The shortest OrgKey encryption passphrase accepted.</summary>
        public const int EncryptionKeyMinLength = 32;

        /// <summary>Gets or sets a value indicating whether MattMoney is the payment gateway (false: the stub of PaymentGateway:Stub).</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets or sets the MattMoney PaymentGateway host, absolute, ending with a slash (https; http only for a loopback test host).</summary>
        public string BaseUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the passphrase the OrgKeys are encrypted with in SQL Server, at least 32 characters (secret; keep it in the vault).</summary>
        public string OrgKeyEncryptionKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the timeout of one MattMoney call, in seconds (30 by default).</summary>
        public int TimeoutSeconds { get; set; } = 30;
    }
}
