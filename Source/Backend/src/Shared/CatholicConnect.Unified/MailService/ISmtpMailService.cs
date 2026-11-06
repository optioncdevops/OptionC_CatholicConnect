namespace CatholicConnect.Unified.MailService
{
    /// <summary>
    /// Sends HTML e-mail through SMTP using the SMTPMailConfig settings.
    /// </summary>
    public interface ISmtpMailService
    {
        /// <summary>
        /// Wraps a mail body in the branded HTML shell (colours, disclaimer, contact address).
        /// </summary>
        /// <param name="mailContent">Inner HTML of the mail.</param>
        /// <returns>The complete HTML body.</returns>
        string FormatMailContent(string mailContent);

        /// <summary>
        /// Sends one HTML mail; a failed send is retried once.
        /// </summary>
        /// <param name="mailSubject">Subject line.</param>
        /// <param name="mailContent">Inner HTML of the mail (the branded shell is added).</param>
        /// <param name="toAddress">Recipient address(es), separated by semicolons.</param>
        /// <param name="cCAddress">Copy address(es), separated by semicolons; the configured CCMailId is used when blank.</param>
        /// <param name="attachmentFile">File path(s) to attach, separated by commas.</param>
        /// <param name="bCCAddress">Blind-copy address(es), separated by semicolons.</param>
        /// <param name="cancellationToken">Cancels the send.</param>
        /// <returns>True when the mail was sent; false when sending is disabled, not configured or failed.</returns>
        Task<bool> SendMailAsync(string mailSubject, string mailContent, string toAddress, string cCAddress = "", string attachmentFile = "", string bCCAddress = "", CancellationToken cancellationToken = default);
    }
}
