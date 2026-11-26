namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of <see cref="IPasswordResetRepository"/>: it answers the configured account or row count and records what the service sent (only hashes, never a token).
    /// </summary>
    public sealed class FakePasswordResetRepository: IPasswordResetRepository
    {
        /// <summary>Gets or sets the account CreateTokenAsync and GetValidTokenAsync return, or null for "no usable account / token".</summary>
        public PasswordResetUserResult? User { get; set; }

        /// <summary>Gets or sets the number of rows ResetPasswordAsync answers.</summary>
        public int ResetRows { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the e-mail of the last CreateTokenAsync call.</summary>
        public string? CreatedForEmail { get; private set; }

        /// <summary>Gets the hash the service sent to the last call.</summary>
        public string? LastTokenHash { get; private set; }

        /// <summary>Gets the new password of the last ResetPasswordAsync call.</summary>
        public string? LastNewPassword { get; private set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Records a read of a token.</summary>
        /// <param name="tokenHash">The hash.</param>
        /// <returns>The configured account.</returns>
        public Task<PasswordResetUserResult?> GetValidTokenAsync(string tokenHash)
        {
            Calls++;
            LastTokenHash = tokenHash;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(User);
        }

        /// <summary>Records the creation of a token.</summary>
        /// <param name="email">The e-mail.</param>
        /// <param name="tokenHash">The hash.</param>
        /// <returns>The configured account.</returns>
        public Task<PasswordResetUserResult?> CreateTokenAsync(string email, string tokenHash)
        {
            Calls++;
            CreatedForEmail = email;
            LastTokenHash = tokenHash;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(User);
        }

        /// <summary>Records a reset.</summary>
        /// <param name="tokenHash">The hash.</param>
        /// <param name="newPassword">The new password.</param>
        /// <returns>The configured row count.</returns>
        public Task<int> ResetPasswordAsync(string tokenHash, string newPassword)
        {
            Calls++;
            LastTokenHash = tokenHash;
            LastNewPassword = newPassword;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ResetRows);
        }
    }

    /// <summary>
    /// Hand-written fake of <see cref="ISmtpMailService"/>: it records the mails the service asks for and never sends one.
    /// </summary>
    public sealed class FakeSmtpMailService: ISmtpMailService
    {
        /// <summary>Gets or sets the answer of SendMailAsync (false stands for "mail is off or the send failed").</summary>
        public bool Sent { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether SendMailAsync throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets a gate the send waits for (a slow SMTP server); null means the send completes at once.</summary>
        public TaskCompletionSource<bool>? Gate { get; set; }

        /// <summary>Gets the subject of the last mail.</summary>
        public string? Subject { get; private set; }

        /// <summary>Gets the HTML body of the last mail.</summary>
        public string? Body { get; private set; }

        /// <summary>Gets the recipient of the last mail.</summary>
        public string? To { get; private set; }

        /// <summary>Gets the number of mails that were asked for.</summary>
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
        /// <param name="cCAddress">Unused.</param>
        /// <param name="attachmentFile">Unused.</param>
        /// <param name="bCCAddress">Unused.</param>
        /// <param name="cancellationToken">Unused.</param>
        /// <returns>The configured answer.</returns>
        public Task<bool> SendMailAsync(string mailSubject, string mailContent, string toAddress, string cCAddress = "", string attachmentFile = "", string bCCAddress = "", CancellationToken cancellationToken = default)
        {
            Mails++;
            Subject = mailSubject;
            Body = mailContent;
            To = toAddress;
            return Throws ? throw new InvalidOperationException("test") : Gate?.Task ?? Task.FromResult(Sent);
        }
    }
}
