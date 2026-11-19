namespace CatholicConnect.Unified.EventPortal
{
    /// <summary>
    /// Typed binding of the "MattMoney" configuration section: where the Event service reaches MattMoney, the payment provider of the legacy event portal, to start the
    /// online payment of a booking. Empty means no provider is set up and a paid booking stays Pending Payment.
    /// </summary>
    public class MattMoneySetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "MattMoney";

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
        /// Gets a value indicating whether a provider is set up (the address is not empty).
        /// </summary>
        public bool IsConfigured => BaseUrl.Length > 0;
    }
}
