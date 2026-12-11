namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ISmtpMailService: records every mail and answers the configured result.
    /// </summary>
    public sealed class FakeSmtpMailService: ISmtpMailService
    {
        /// <summary>Gets the mails sent, in order (subject, body, recipient).</summary>
        public List<(string Subject, string Body, string To)> Sent { get; } = [];

        /// <summary>Gets or sets the answer of SendMailAsync.</summary>
        public bool Answer { get; set; } = true;

        /// <summary>Returns the body unchanged.</summary>
        /// <param name="mailContent">The body.</param>
        /// <returns>The body.</returns>
        public string FormatMailContent(string mailContent)
        {
            return mailContent;
        }

        /// <summary>Records the mail and returns the configured answer.</summary>
        /// <param name="mailSubject">The subject.</param>
        /// <param name="mailContent">The body.</param>
        /// <param name="toAddress">The recipient.</param>
        /// <param name="cCAddress">The copy address.</param>
        /// <param name="attachmentFile">The attachments.</param>
        /// <param name="bCCAddress">The blind-copy address.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The configured answer.</returns>
        public Task<bool> SendMailAsync(string mailSubject, string mailContent, string toAddress, string cCAddress = "", string attachmentFile = "", string bCCAddress = "", CancellationToken cancellationToken = default)
        {
            Sent.Add((mailSubject, mailContent, toAddress));
            return Task.FromResult(Answer);
        }
    }
}