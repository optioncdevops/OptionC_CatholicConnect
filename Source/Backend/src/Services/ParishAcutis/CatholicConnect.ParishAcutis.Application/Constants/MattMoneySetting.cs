using CatholicConnect.Unified.EventPortal;

namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// The MattMoney settings of the ParishAcutis service (section MattMoney), used by the Payment Settings tab of Edit Organization (owner decision 2026-12-01: the payment
    /// settings of the Donor and Event organisations are entered in the Acutis portal). BaseUrl is MattMoney's PaymentGateway host, where a new Organization Key is checked
    /// (api/FuzeHealthCheck). OrgKeyEncryptionKey is the passphrase the keys are stored with in dbo.OrganizationPayment of optionccom_ed and MUST be the same value as the Donor
    /// API's MattMoney:OrgKeyEncryptionKey, which decrypts them for every payment. It is a secret: user-secrets in Development, the environment elsewhere; every committed file
    /// holds an empty value. Missing settings do not stop the API: only a save of the Payment Settings tab is refused.
    /// </summary>
    public class MattMoneySetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "MattMoney";

        /// <summary>The name of the HttpClient of the MattMoney calls (IHttpClientFactory).</summary>
        public const string HttpClientName = "MattMoney";

        /// <summary>The call that checks an OrgKey and the processor without moving money (POST api/FuzeHealthCheck).</summary>
        public const string HealthCheckPath = "api/FuzeHealthCheck";

        /// <summary>The shortest OrgKey encryption passphrase accepted.</summary>
        public const int EncryptionKeyMinLength = 32;

        /// <summary>The longest OrgKey encryption passphrase accepted (@EncryptionKey nvarchar(128)).</summary>
        public const int EncryptionKeyMaxLength = 128;

        /// <summary>MattMoney's statusCode of an approved call.</summary>
        public const int ResultCodeApproved = 0;

        /// <summary>Gets or sets the MattMoney PaymentGateway host, absolute; trimmed and always ending with one slash (empty when not set).</summary>
        public string BaseUrl
        {
            get;
            set => field = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().TrimEnd('/') + "/";
        } = string.Empty;

        /// <summary>Gets or sets the passphrase the keys are encrypted with in SQL Server, 32 to 128 characters; when it is not set the built-in MattMoneyKeyDefaults.OrgKeyPassphrase of CatholicConnect.Unified is used (owner decision 2026-12-09), the same value as the Event API.</summary>
        public string OrgKeyEncryptionKey { get; set => field = string.IsNullOrWhiteSpace(value) ? MattMoneyKeyDefaults.OrgKeyPassphrase : value.Trim(); } = MattMoneyKeyDefaults.OrgKeyPassphrase;

        /// <summary>Gets or sets the timeout of one MattMoney call, in seconds (30 by default).</summary>
        public int TimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// Gets a value indicating whether the base URL is an absolute https address (http only for a loopback test host, as the Donor API requires: the Organization Key
        /// travels in the body) and the passphrase has an accepted length.
        /// </summary>
        public bool IsConfigured => Uri.TryCreate(BaseUrl, UriKind.Absolute, out var root) && (root.Scheme == Uri.UriSchemeHttps || (root.Scheme == Uri.UriSchemeHttp && root.IsLoopback)) && OrgKeyEncryptionKey.Length is >= EncryptionKeyMinLength and <= EncryptionKeyMaxLength;
    }
}
