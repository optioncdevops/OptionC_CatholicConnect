namespace CatholicConnect.Unified.MailService
{
    /// <summary>
    /// Typed binding of the "SMTPMailConfig" configuration section. The flag-style values are text ("1" / "0") to keep
    /// the appsettings files compatible with the other solutions.
    /// </summary>
    public class SmtpMailConfig
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "SMTPMailConfig";

        /// <summary>Gets or sets "1" to send mail; any other value turns sending off (the default).</summary>
        public string SendMailFlag { get; set; } = "0";

        /// <summary>Gets or sets the SMTP server host name.</summary>
        public string SMTPServer { get; set; } = string.Empty;

        /// <summary>Gets or sets the SMTP port (587 when blank or invalid).</summary>
        public string SMTPPort { get; set; } = "587";

        /// <summary>Gets or sets the sender display name.</summary>
        public string DisplayName { get; set; } = "Catholic Connect";

        /// <summary>Gets or sets the SMTP user name, which is also the sender address.</summary>
        public string MUserName { get; set; } = string.Empty;

        /// <summary>Gets or sets the SMTP password; supply it from a secret store, never commit it.</summary>
        public string MPassword { get; set; } = string.Empty;

        /// <summary>Gets or sets "1" to use SSL/TLS (the default).</summary>
        public string IsSSLEnabled { get; set; } = "1";

        /// <summary>Gets or sets the contact address named in the mail disclaimer.</summary>
        public string ContactUsMailId { get; set; } = string.Empty;

        /// <summary>Gets or sets the default copy address(es), separated by semicolons.</summary>
        public string CCMailId { get; set; } = string.Empty;

        /// <summary>Gets or sets the URL of the login page that mails link to; the link is left out when blank.</summary>
        public string LoginURL { get; set; } = string.Empty;

        /// <summary>Gets a value indicating whether sending is switched on.</summary>
        public bool IsSendEnabled => string.Equals(SendMailFlag?.Trim(), "1", StringComparison.Ordinal);

        /// <summary>Gets a value indicating whether the server and user name are filled in.</summary>
        public bool IsConfigured => !string.IsNullOrWhiteSpace(SMTPServer) && !string.IsNullOrWhiteSpace(MUserName);

        /// <summary>Gets a value indicating whether SSL/TLS is used.</summary>
        public bool UseSsl => string.Equals(IsSSLEnabled?.Trim(), "1", StringComparison.Ordinal);

        /// <summary>Gets the port number, 587 when SMTPPort is not a positive number.</summary>
        public int PortNumber => int.TryParse(SMTPPort, NumberStyles.None, CultureInfo.InvariantCulture, out int port) && port > 0 ? port : 587;
    }
}
