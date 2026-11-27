namespace CatholicConnect.Unified.MailService
{
    /// <summary>
    /// SMTP implementation of <see cref="ISmtpMailService"/> built on System.Net.Mail.
    /// The HTML of the mail shell and of the mail bodies is in <see cref="MailContents"/>.
    /// </summary>
    /// <param name="options">The SMTPMailConfig settings.</param>
    /// <param name="logger">Logger for send results.</param>
    public partial class SmtpMailService(IOptions<SmtpMailConfig> options, ILogger<SmtpMailService> logger) : ISmtpMailService
    {
        private const int MaximumAttempts = 2;

        private readonly SmtpMailConfig _config = options.Value;

        /// <summary>
        /// Wraps a mail body in the branded HTML shell (colours, disclaimer, contact address).
        /// </summary>
        /// <remarks>
        /// The shell comes from <see cref="MailContents"/> and shows the configured ContactUsMailId as the contact address.
        /// <paramref name="mailContent"/> is inserted as HTML, so the caller must encode any user-supplied text in it.
        /// </remarks>
        /// <param name="mailContent">Inner HTML of the mail.</param>
        /// <returns>The complete HTML body.</returns>
        public string FormatMailContent(string mailContent)
        {
            return MailContents.BrandedShell(mailContent, _config.ContactUsMailId);
        }

        /// <summary>
        /// Sends one HTML mail; a failed send is retried once.
        /// </summary>
        /// <remarks>
        /// Nothing is sent, and false is returned, when sending is switched off (IsSendEnabled) or the SMTP settings are
        /// incomplete (IsConfigured); both cases are logged. The configured CCMailId is used when <paramref name="cCAddress"/> is
        /// blank. An attachment that cannot be read is logged and skipped, and the mail is still sent without it. At most two
        /// attempts are made, and the failure of each is logged; the exception is never thrown to the caller.
        /// </remarks>
        /// <param name="mailSubject">Subject line.</param>
        /// <param name="mailContent">Inner HTML of the mail (the branded shell is added).</param>
        /// <param name="toAddress">Recipient address(es), separated by semicolons.</param>
        /// <param name="cCAddress">Copy address(es), separated by semicolons; the configured CCMailId is used when blank.</param>
        /// <param name="attachmentFile">File path(s) to attach, separated by commas.</param>
        /// <param name="bCCAddress">Blind-copy address(es), separated by semicolons.</param>
        /// <param name="cancellationToken">Cancels the send.</param>
        /// <returns>True when the mail was sent; false when sending is disabled, not configured or failed.</returns>
        public async Task<bool> SendMailAsync(string mailSubject, string mailContent, string toAddress, string cCAddress = "", string attachmentFile = "", string bCCAddress = "", CancellationToken cancellationToken = default)
        {
            if (!_config.IsSendEnabled)
            {
                LogSendSkipped(toAddress);
                return false;
            }

            if (!_config.IsConfigured)
            {
                LogNotConfigured();
                return false;
            }

            string copyAddress = string.IsNullOrWhiteSpace(cCAddress) ? _config.CCMailId : cCAddress;

            for (int attempt = 1; attempt <= MaximumAttempts; attempt++)
            {
                try
                {
                    using var mail = BuildMessage(mailSubject, mailContent, toAddress, copyAddress, bCCAddress, attachmentFile);
                    using var smtpClient = CreateClient();

                    await smtpClient.SendMailAsync(mail, cancellationToken);
                    LogMailSent(toAddress);
                    return true;
                }
                catch (Exception exception) when (exception is SmtpException or FormatException or InvalidOperationException or IOException)
                {
                    LogSendMailError(exception);
                }
            }

            return false;
        }

        [LoggerMessage(Level = LogLevel.Information, Message = SmtpLogMessages.SendSkipped)]
        private partial void LogSendSkipped(string to);

        [LoggerMessage(Level = LogLevel.Warning, Message = SmtpLogMessages.NotConfigured)]
        private partial void LogNotConfigured();

        [LoggerMessage(Level = LogLevel.Information, Message = SmtpLogMessages.MailSent)]
        private partial void LogMailSent(string to);

        [LoggerMessage(Level = LogLevel.Error, Message = SmtpLogMessages.AttachmentFailed)]
        private partial void LogAttachmentError(Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = SmtpLogMessages.SendFailed)]
        private partial void LogSendMailError(Exception exception);

        private static void AddAddresses(MailAddressCollection collection, string? addresses)
        {
            if (string.IsNullOrWhiteSpace(addresses))
            {
                return;
            }

            foreach (string address in addresses.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                collection.Add(address);
            }
        }

        private MailMessage BuildMessage(string subject, string content, string toAddress, string copyAddress, string blindCopyAddress, string attachmentFile)
        {
            var mail = new MailMessage
            {
                From = new MailAddress(_config.MUserName.Trim(), _config.DisplayName.Trim()),
                Subject = subject,
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = true,
                Body = FormatMailContent(content)
            };

            AddAddresses(mail.To, toAddress);
            AddAddresses(mail.CC, copyAddress);
            AddAddresses(mail.Bcc, blindCopyAddress);
            AddAttachments(mail, attachmentFile);
            return mail;
        }

        private SmtpClient CreateClient()
        {
            return new SmtpClient(_config.SMTPServer.Trim(), _config.PortNumber)
            {
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_config.MUserName.Trim(), _config.MPassword),
                EnableSsl = _config.UseSsl
            };
        }

        private void AddAttachments(MailMessage mail, string? attachmentFile)
        {
            if (string.IsNullOrWhiteSpace(attachmentFile))
            {
                return;
            }

            foreach (string file in attachmentFile.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                try
                {
                    mail.Attachments.Add(new Attachment(file));
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                {
                    LogAttachmentError(exception);
                }
            }
        }
    }
}
