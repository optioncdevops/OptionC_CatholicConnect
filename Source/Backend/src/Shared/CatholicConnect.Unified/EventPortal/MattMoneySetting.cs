namespace CatholicConnect.Unified.EventPortal
{
    /// <summary>
    /// Typed binding of the "MattMoney" configuration section: where the Event service reaches MattMoney, the payment provider, to charge the card of a booking, and the key
    /// that opens the payment keys saved per organisation. An empty address or a missing key means no provider is set up and a paid booking stays Pending Payment.
    /// </summary>
    public class MattMoneySetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "MattMoney";

        /// <summary>The shortest key that opens the stored payment keys (the same rule as the Donor and ParishAcutis services).</summary>
        public const int EncryptionKeyMinLength = 32;

        /// <summary>
        /// Gets or sets the address of MattMoney (MattMoney:BaseUrl, the legacy MMAPIurl), for example "https://mattmoney.example.org/". The value differs per environment and
        /// is not a secret; it is trimmed and ends with a slash, and an empty value means no provider is set up.
        /// </summary>
        public string BaseUrl
        {
            get;
            set
            {
                string trimmed = value?.Trim() ?? string.Empty;
                field = trimmed.Length == 0 || trimmed.EndsWith('/') ? trimmed : trimmed + "/";
            }
        } = string.Empty;

        /// <summary>
        /// Gets or sets the passphrase that opens the organisation keys stored in dbo.OrganizationPayment (MattMoney:OrgKeyEncryptionKey): the SAME value as in the ParishAcutis
        /// and Donor APIs. When it is not set the built-in MattMoneyKeyDefaults.OrgKeyPassphrase is used (owner decision 2026-12-09). It is never logged.
        /// </summary>
        public string OrgKeyEncryptionKey { get; set => field = string.IsNullOrWhiteSpace(value) ? MattMoneyKeyDefaults.OrgKeyPassphrase : value.Trim(); } = MattMoneyKeyDefaults.OrgKeyPassphrase;

        /// <summary>
        /// Gets or sets the seconds a call to MattMoney may take before it is given up (MattMoney:TimeoutSeconds).
        /// </summary>
        public int TimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// Gets or sets a value indicating whether the development stub replaces MattMoney (MattMoney:UseStub): it charges nothing and confirms the payment, and it works only in the
        /// Development environment. True only in appsettings.Development.json.
        /// </summary>
        public bool UseStub { get; set; }

        /// <summary>
        /// Gets a value indicating whether a provider is set up: the address is not empty and the key that opens the stored payment keys is long enough.
        /// </summary>
        public bool IsConfigured => BaseUrl.Length > 0 && OrgKeyEncryptionKey.Length >= EncryptionKeyMinLength;
    }
}
