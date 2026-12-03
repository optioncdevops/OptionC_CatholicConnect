namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IAuthenticationRepository: answers with the values a test sets and records what it was asked. It compares
    /// passwords the way the procedures do in SQL Server (exact, ordinal), so the service sees only the outcome.
    /// </summary>
    public sealed class FakeAuthenticationRepository: IAuthenticationRepository
    {
        /// <summary>Gets or sets the answer of the look-ups.</summary>
        public AccountLookupResult Lookup { get; set; } = new();

        /// <summary>Gets or sets the password of the account as the database would decrypt it.</summary>
        public string? AccountPassword { get; set; }

        /// <summary>Gets or sets the answer of HasAccessAsync.</summary>
        public bool HasAccess { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the user asked for by the last GetAccountByIdAsync call.</summary>
        public int RequestedUserId { get; private set; }

        /// <summary>Gets the organisation asked for by the last GetAccountByIdAsync call.</summary>
        public int RequestedOrganizationId { get; private set; }

        /// <summary>Gets the role asked for by the last GetAccountByIdAsync call.</summary>
        public int RequestedRoleId { get; private set; }

        /// <summary>Gets the e-mail passed to the last GetAccountByEmailAsync call.</summary>
        public string? SignInEmail { get; private set; }

        /// <summary>Gets the password passed to the last GetAccountByEmailAsync call.</summary>
        public string? SignInPassword { get; private set; }

        /// <summary>Gets the input of the last ChangePasswordAsync call.</summary>
        public ChangePasswordDTO? PasswordChange { get; private set; }

        /// <summary>Gets the number of HasAccessAsync calls.</summary>
        public int AccessChecks { get; private set; }

        /// <summary>Records the e-mail and password and returns the configured look-up, with PasswordMatches set as the procedure would set it.</summary>
        /// <param name="email">The trimmed e-mail.</param>
        /// <param name="password">The typed password.</param>
        /// <returns>The configured look-up.</returns>
        public Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password)
        {
            SignInEmail = email;
            SignInPassword = password;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            Lookup.Account?.PasswordMatches = AccountPassword is not null && string.Equals(AccountPassword, password, StringComparison.Ordinal);

            return Task.FromResult(Lookup);
        }

        /// <summary>Records the user, organisation and role and returns the configured look-up.</summary>
        /// <param name="userId">The user asked for.</param>
        /// <param name="organizationId">The organisation asked for.</param>
        /// <param name="roleId">The role asked for.</param>
        /// <returns>The configured look-up.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync(int userId, int organizationId, int roleId)
        {
            RequestedUserId = userId;
            RequestedOrganizationId = organizationId;
            RequestedRoleId = roleId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Lookup);
        }

        /// <summary>Counts the call and returns the configured answer.</summary>
        /// <returns>The configured answer.</returns>
        public Task<bool> HasAccessAsync()
        {
            AccessChecks++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(HasAccess);
        }

        /// <summary>Records the input and changes the password only when the current one is right, as the procedure does.</summary>
        /// <param name="input">The current and the new password.</param>
        /// <returns>1 when the current password is right, otherwise 0.</returns>
        public Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            PasswordChange = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            bool matches = AccountPassword is not null && string.Equals(AccountPassword, input.CurrentPassword, StringComparison.Ordinal);
            if (matches)
            {
                AccountPassword = input.NewPassword;
            }

            return Task.FromResult(matches ? 1 : 0);
        }
    }

    /// <summary>
    /// Hand-written fake of IJwtTokenGenerator: a fixed token, recording the account it signed.
    /// </summary>
    public sealed class FakeJwtTokenGenerator: IJwtTokenGenerator
    {
        /// <summary>Gets the account of the last token.</summary>
        public AccountBaseResult? SignedAccount { get; private set; }

        /// <summary>Returns a fixed token.</summary>
        /// <param name="account">The account to sign.</param>
        /// <returns>The fixed token.</returns>
        public TokenResult CreateToken(AccountBaseResult account)
        {
            SignedAccount = account;
            return new TokenResult { Token = "token", ExpiresAt = DateTime.UnixEpoch };
        }
    }

    /// <summary>
    /// Hand-written fake of IPasswordResetRepository: records the hashes and answers the configured account and row count.
    /// </summary>
    public sealed class FakePasswordResetRepository: IPasswordResetRepository
    {
        /// <summary>Gets or sets the account CreateTokenAsync answers (null: unknown, deleted, deactivated or rate-limited).</summary>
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
            Body = mailContent;
            To = toAddress;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Sent);
        }
    }

    /// <summary>
    /// Hand-written fake of IRegistrationRepository: answers the configured values and records the inputs.
    /// </summary>
    public sealed class FakeRegistrationRepository: IRegistrationRepository
    {
        /// <summary>Gets or sets the organisations answered.</summary>
        public List<OrganizationResult> Organizations { get; set; } = [];

        /// <summary>Gets or sets the e-mail status answered.</summary>
        public EmailCheckResult? Status { get; set; }

        /// <summary>Gets or sets the sign-up outcome code answered.</summary>
        public int Outcome { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last sign-up input.</summary>
        public SignUpDTO? SignUp { get; private set; }

        /// <summary>Returns the configured organisations.</summary>
        /// <returns>The organisations.</returns>
        public Task<List<OrganizationResult>> GetOrganizationsAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Organizations);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The status.</returns>
        public Task<EmailCheckResult?> CheckEmailAsync(CheckEmailDTO input)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The sign-up form.</param>
        /// <returns>The outcome code.</returns>
        public Task<int> SignUpAsync(SignUpDTO input)
        {
            SignUp = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// The user contexts the service tests use.
    /// </summary>
    public static class TestUsers
    {
        /// <summary>A signed-in Admin (role 2) of organisation 1047.</summary>
        /// <returns>The user context.</returns>
        public static UserContextData Admin()
        {
            return new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = 2 };
        }

        /// <summary>A request without a user.</summary>
        /// <returns>An empty user context.</returns>
        public static UserContextData Anonymous()
        {
            return new UserContextData();
        }
    }

    /// <summary>
    /// Hand-written fake of ICfrLaunchClient: answers the exchange a test sets (null = CFR refused the code) and records the codes it was given.
    /// </summary>
    public sealed class FakeCfrLaunchClient: ICfrLaunchClient
    {
        /// <summary>Gets or sets the answer of the exchange; null means CFR refused the code.</summary>
        public CfrLaunchExchangeResult? Answer { get; set; } = new() { CfrUserId = Guid.Parse("11111111-1111-1111-1111-111111111111"), Email = "user@example.org", Token = "cfr-token", ProductId = Guid.Parse("22222222-2222-2222-2222-222222222222") };

        /// <summary>Gets or sets a value indicating whether the exchange throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the launch codes received, in order.</summary>
        public List<string> Codes { get; } = [];

        /// <summary>Gets the apps (CFR products) whose client exchanged each code, in order.</summary>
        public List<EDApp> Apps { get; } = [];

        /// <summary>Records the app and the code and returns the configured answer.</summary>
        /// <param name="app">The app whose product client exchanges the code.</param>
        /// <param name="code">The one-time launch code.</param>
        /// <returns>The configured answer.</returns>
        public Task<CfrLaunchExchangeResult?> ExchangeCodeAsync(EDApp app, string code)
        {
            Apps.Add(app);
            Codes.Add(code);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of ICfrLaunchRouter: answers the redirect and the redeemed hand-over a test sets (null = stay, null = refused) and records the calls it received.
    /// </summary>
    public sealed class FakeCfrLaunchRouter: ICfrLaunchRouter
    {
        /// <summary>Gets or sets the address of the other app answered by GetRedirectUrlAsync; null means the person stays.</summary>
        public string? Redirect { get; set; }

        /// <summary>Gets or sets the address of the other app answered by GetHandOverUrlAsync (a person with no access here); null means no hand-over.</summary>
        public string? HandOver { get; set; }

        /// <summary>Gets the apps that asked for a hand-over of a person with no access.</summary>
        public List<EDApp> HandOvers { get; } = [];

        /// <summary>Gets or sets what RedeemTransferAsync answers; null means the hand-over is unknown, used or expired.</summary>
        public CfrLaunchExchangeResult? TransferAnswer { get; set; } = new() { CfrUserId = Guid.Parse("11111111-1111-1111-1111-111111111111"), Email = "user@example.org", Token = "cfr-token", ProductId = Guid.Parse("22222222-2222-2222-2222-222222222222") };

        /// <summary>Gets the launches decided, as the account, the app that was opened and what CFR proved.</summary>
        public List<(int UserId, EDApp App, CfrLaunchExchangeResult Exchange)> Launches { get; } = [];

        /// <summary>Gets the hand-over tokens redeemed.</summary>
        public List<string> Redeemed { get; } = [];

        /// <summary>Gets the sign-ins recorded, as the account and the app.</summary>
        public List<(int UserId, EDApp App)> Recorded { get; } = [];

        /// <summary>Records the launch and returns the configured redirect.</summary>
        /// <param name="userId">The account.</param>
        /// <param name="currentApp">The app that was opened.</param>
        /// <param name="exchange">What CFR proved.</param>
        /// <returns>The configured redirect.</returns>
        public Task<string?> GetRedirectUrlAsync(int userId, EDApp currentApp, CfrLaunchExchangeResult exchange)
        {
            Launches.Add((userId, currentApp, exchange));
            return Task.FromResult(Redirect);
        }

        /// <summary>Records the request and returns the configured hand-over.</summary>
        /// <param name="currentApp">The app that was opened.</param>
        /// <param name="exchange">What CFR proved.</param>
        /// <returns>The configured hand-over.</returns>
        public Task<string?> GetHandOverUrlAsync(EDApp currentApp, CfrLaunchExchangeResult exchange)
        {
            HandOvers.Add(currentApp);
            return Task.FromResult(HandOver);
        }

        /// <summary>Records the token and returns the configured answer.</summary>
        /// <param name="transferToken">The hand-over token.</param>
        /// <returns>The configured answer.</returns>
        public Task<CfrLaunchExchangeResult?> RedeemTransferAsync(string transferToken)
        {
            Redeemed.Add(transferToken);
            return Task.FromResult(TransferAnswer);
        }

        /// <summary>Records the sign-in.</summary>
        /// <param name="userId">The account.</param>
        /// <param name="app">The app.</param>
        /// <returns>A completed task.</returns>
        public Task RecordSignInAsync(int userId, EDApp app)
        {
            Recorded.Add((userId, app));
            return Task.CompletedTask;
        }
    }
}
