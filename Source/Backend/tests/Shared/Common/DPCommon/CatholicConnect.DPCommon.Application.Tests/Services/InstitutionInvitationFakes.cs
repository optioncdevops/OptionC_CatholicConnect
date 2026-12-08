namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// A hand-written fake of IInstitutionInvitationService: records the institutions it was asked to invite and answers a configured outcome; revoke and replace answer a
    /// configured ResultArgs.
    /// </summary>
    public sealed class FakeInstitutionInvitationService: IInstitutionInvitationService
    {
        /// <summary>Gets the institutions InviteAdminAsync was called with, in order.</summary>
        public List<int> InvitedInstitutions { get; } = [];

        /// <summary>Gets or sets the outcome every call answers.</summary>
        public InstitutionInvitationOutcome Outcome { get; set; } = InstitutionInvitationOutcome.Invited;

        /// <summary>Records the institution and answers the configured outcome.</summary>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The configured outcome.</returns>
        public Task<InstitutionInvitationOutcome> InviteAdminAsync(int institutionId)
        {
            InvitedInstitutions.Add(institutionId);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the institution and answers the configured outcome.</summary>
        /// <param name="institutionId">The institution.</param>
        /// <param name="staffId">The staff row, or null for the Admin.</param>
        /// <returns>The configured outcome.</returns>
        public Task<InstitutionInvitationOutcome> InviteStaffAsync(int institutionId, int? staffId)
        {
            InvitedInstitutions.Add(institutionId);
            return Task.FromResult(Outcome);
        }

        /// <summary>Gets or sets the answer of RevokeAdminAsync and ReplaceAdminAsync.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Answers the configured ResultArgs.</summary>
        /// <param name="input">The institution and the staff row (ignored).</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RevokeAdminAsync(InstitutionAdministratorRevokeDTO input)
        {
            return Task.FromResult(Answer);
        }

        /// <summary>Answers the configured ResultArgs.</summary>
        /// <param name="input">The institution and the new Admin (ignored).</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReplaceAdminAsync(InstitutionAdministratorReplaceDTO input)
        {
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// A hand-written fake of IInstitutionInvitationRepository: records the input and answers a configured row, or throws.
    /// </summary>
    public sealed class FakeInstitutionInvitationRepository: IInstitutionInvitationRepository
    {
        /// <summary>Gets the inputs InviteAsync was called with.</summary>
        public List<InstitutionInvitationDTO> Inputs { get; } = [];

        /// <summary>Gets or sets the row InviteAsync answers (null = nothing to invite).</summary>
        public InstitutionInvitationResult? Row { get; set; }

        /// <summary>Gets or sets a value indicating whether InviteAsync throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Records the input and answers the configured row, or throws.</summary>
        /// <param name="input">The invitation input.</param>
        /// <returns>The configured row.</returns>
        public Task<InstitutionInvitationResult?> InviteAsync(InstitutionInvitationDTO input)
        {
            Inputs.Add(input);
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Row);
        }

        /// <summary>Gets the inputs RevokeAsync and ReplaceAsync were called with, in order.</summary>
        public List<InstitutionAdministratorDTO> AdministratorInputs { get; } = [];

        /// <summary>Gets or sets the result RevokeAsync and ReplaceAsync answer (a count, a new staff id, or a refusal code).</summary>
        public int AdministratorResult { get; set; } = 1;

        /// <summary>Records the input and answers the configured result, or throws.</summary>
        /// <param name="input">The institution and the staff row.</param>
        /// <returns>The configured result.</returns>
        public Task<int> RevokeAsync(InstitutionAdministratorRevokeDTO input)
        {
            AdministratorInputs.Add(input);
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(AdministratorResult);
        }

        /// <summary>Records the input and answers the configured result, or throws.</summary>
        /// <param name="input">The institution and the new Admin.</param>
        /// <returns>The configured result.</returns>
        public Task<int> ReplaceAsync(InstitutionAdministratorReplaceDTO input)
        {
            AdministratorInputs.Add(input);
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(AdministratorResult);
        }
    }

    /// <summary>
    /// An IOptionsMonitor that always answers the same settings object (the test may change its properties between calls).
    /// </summary>
    /// <typeparam name="T">The settings type.</typeparam>
    /// <param name="value">The settings object.</param>
    public sealed class StaticOptionsMonitor<T>(T value): IOptionsMonitor<T>
    {
        /// <summary>Gets the settings object.</summary>
        public T CurrentValue => value;

        /// <summary>Answers the settings object whatever the name.</summary>
        /// <param name="name">The options name (ignored).</param>
        /// <returns>The settings object.</returns>
        public T Get(string? name)
        {
            return value;
        }

        /// <summary>Change notifications are not used by the tests.</summary>
        /// <param name="listener">The listener (ignored).</param>
        /// <returns>Null: nothing to dispose.</returns>
        public IDisposable? OnChange(Action<T, string?> listener)
        {
            return null;
        }
    }

    /// <summary>
    /// A hand-written fake of ISmtpMailService: records every mail and answers a configured send result, or throws.
    /// </summary>
    public sealed class FakeInvitationMailService: ISmtpMailService
    {
        /// <summary>Gets the mails asked for: subject, body and recipient.</summary>
        public List<(string Subject, string Body, string To)> Sent { get; } = [];

        /// <summary>Gets or sets the result SendMailAsync answers.</summary>
        public bool Result { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether SendMailAsync throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Answers the content unchanged.</summary>
        /// <param name="mailContent">The inner HTML.</param>
        /// <returns>The same text.</returns>
        public string FormatMailContent(string mailContent)
        {
            return mailContent;
        }

        /// <summary>Records the mail and answers the configured result, or throws.</summary>
        /// <param name="mailSubject">Subject line.</param>
        /// <param name="mailContent">Body.</param>
        /// <param name="toAddress">Recipient.</param>
        /// <param name="cCAddress">Copy (ignored).</param>
        /// <param name="attachmentFile">Attachment (ignored).</param>
        /// <param name="bCCAddress">Blind copy (ignored).</param>
        /// <param name="cancellationToken">Cancellation (ignored).</param>
        /// <returns>The configured result.</returns>
        public Task<bool> SendMailAsync(string mailSubject, string mailContent, string toAddress, string cCAddress = "", string attachmentFile = "", string bCCAddress = "", CancellationToken cancellationToken = default)
        {
            Sent.Add((mailSubject, mailContent, toAddress));
            return Throws ? throw new InvalidOperationException("Mail failure.") : Task.FromResult(Result);
        }
    }
}
