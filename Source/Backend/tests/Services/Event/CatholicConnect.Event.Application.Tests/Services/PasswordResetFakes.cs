namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IPasswordResetRepository: records the hashes and answers the configured account and row count.
    /// </summary>
    public sealed class FakePasswordResetRepository: IPasswordResetRepository
    {
        /// <summary>Gets or sets the account CreateTokenAsync answers (null: unknown, deleted, not an organiser or rate-limited).</summary>
        public PasswordResetUserResult? User { get; set; }

        /// <summary>Gets or sets the rows ResetPasswordAsync answers.</summary>
        public int ResetRows { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the e-mail of the last CreateTokenAsync call.</summary>
        public string? Email { get; private set; }

        /// <summary>Gets the token hash of the last call.</summary>
        public string? TokenHash { get; private set; }

        /// <summary>Gets the new password of the last ResetPasswordAsync call.</summary>
        public string? NewPassword { get; private set; }

        /// <summary>Records the call and returns the configured account.</summary>
        /// <param name="email">The e-mail.</param>
        /// <param name="tokenHash">The token hash.</param>
        /// <returns>The configured account.</returns>
        public Task<PasswordResetUserResult?> CreateTokenAsync(string email, string tokenHash)
        {
            Email = email;
            TokenHash = tokenHash;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(User);
        }

        /// <summary>Records the call and returns the configured rows.</summary>
        /// <param name="tokenHash">The token hash.</param>
        /// <param name="newPassword">The new password.</param>
        /// <returns>The configured rows.</returns>
        public Task<int> ResetPasswordAsync(string tokenHash, string newPassword)
        {
            TokenHash = tokenHash;
            NewPassword = newPassword;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ResetRows);
        }
    }

    /// <summary>
    /// Hand-written fake of ISmtpMailService: records the last mail and answers the configured outcome; never sends anything.
    /// </summary>
    public sealed class FakeSmtpMailService: ISmtpMailService
    {
        /// <summary>Gets or sets the answer of SendMailAsync (false stands for "mail is off").</summary>
        public bool Sent { get; set; }

        /// <summary>Gets or sets a value indicating whether SendMailAsync throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the body of the last mail.</summary>
        public string? Body { get; private set; }

        /// <summary>Gets the subject of the last mail.</summary>
        public string? Subject { get; private set; }

        /// <summary>Gets the recipient of the last mail.</summary>
        public string? To { get; private set; }

        /// <summary>Gets the number of mails asked for.</summary>
        public int Mails { get; private set; }

        /// <summary>Returns the content unchanged.</summary>
        /// <param name="mailContent">The content.</param>
        /// <returns>The same content.</returns>
        public string FormatMailContent(string mailContent)
        {
            return mailContent;
        }

        /// <summary>Records a mail.</summary>
        /// <param name="mailSubject">The subject.</param>
        /// <param name="mailContent">The body.</param>
        /// <param name="toAddress">The recipient.</param>
        /// <param name="cCAddress">Ignored.</param>
        /// <param name="attachmentFile">Ignored.</param>
        /// <param name="bCCAddress">Ignored.</param>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>The configured outcome.</returns>
        public Task<bool> SendMailAsync(string mailSubject, string mailContent, string toAddress, string cCAddress = "", string attachmentFile = "", string bCCAddress = "", CancellationToken cancellationToken = default)
        {
            Mails++;
            Subject = mailSubject;
            Body = mailContent;
            To = toAddress;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Sent);
        }
    }
}

namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IRequestOrigin: answers the origin a test sets.
    /// </summary>
    public sealed class FakeRequestOrigin: IRequestOrigin
    {
        /// <summary>Gets or sets the origin of the request.</summary>
        public string Origin { get; set; } = string.Empty;
    }

    /// <summary>
    /// Hand-written fake of IBackgroundMailOutbox: keeps the queued mails so a test can read them; never sends anything.
    /// </summary>
    public sealed class FakeBackgroundMailOutbox: IBackgroundMailOutbox
    {
        /// <summary>Gets the mails queued, in order.</summary>
        public List<QueuedMail> Queued { get; } = [];

        /// <summary>Gets the number of mails queued.</summary>
        public int Mails => Queued.Count;

        /// <summary>Gets the last mail queued.</summary>
        public QueuedMail? Last => Queued.Count == 0 ? null : Queued[^1];

        /// <summary>Records the mail.</summary>
        /// <param name="mail">The mail to send.</param>
        public void Enqueue(QueuedMail mail)
        {
            Queued.Add(mail);
        }
    }
}
