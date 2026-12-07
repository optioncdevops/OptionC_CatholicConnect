namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IAuthenticationRepository: answers with the values a test sets and records what it was asked. It compares
    /// passwords the way the procedures do in SQL Server (exact, ordinal), so the service sees only the outcome.
    /// </summary>
    public sealed class FakeAuthenticationRepository: IAuthenticationRepository
    {
        /// <summary>Gets or sets the answer of the look-ups.</summary>
        public AccountLookupResult Lookup { get; set; } = new();

        /// <summary>Gets or sets the password of the account as the database would decrypt it; null when the account has none.</summary>
        public string? AccountPassword { get; set; }

        /// <summary>Gets or sets the access right answered by GetAccessRightAsync for a page without an entry in RightsByFeature.</summary>
        public int AccessRight { get; set; }

        /// <summary>Gets the access right of single pages (feature id to right); a page without an entry gets AccessRight.</summary>
        public Dictionary<int, int> RightsByFeature { get; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the role asked for by the last GetAccountByIdAsync call.</summary>
        public int RequestedRoleId { get; private set; }

        /// <summary>Gets the password passed to the last GetAccountByEmailAsync call.</summary>
        public string? SignInPassword { get; private set; }

        /// <summary>Gets the input of the last ChangePasswordAsync call.</summary>
        public ChangePasswordDTO? PasswordChange { get; private set; }

        /// <summary>Gets or sets the seconds the e-mail address is locked; 0 when it is not.</summary>
        public int LockSeconds { get; set; }

        /// <summary>Gets the wrong passwords counted so far, as Event.SignInThrottle would hold them.</summary>
        public int FailureCount { get; private set; }

        /// <summary>Gets a value indicating whether ClearSignInFailuresAsync was called.</summary>
        public bool FailuresCleared { get; private set; }

        /// <summary>Returns the configured lock.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>The seconds still locked.</returns>
        public Task<int> GetSignInLockSecondsAsync(string email)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(LockSeconds);
        }

        /// <summary>Counts one wrong password and locks the address when the limit of AuthenticationLimits is reached, as the procedure does.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>The seconds the address is locked after this failure.</returns>
        public Task<int> RecordSignInFailureAsync(string email)
        {
            FailureCount++;
            if (FailureCount >= AuthenticationLimits.SignInMaxFailures)
            {
                LockSeconds = (int)TimeSpan.FromMinutes(AuthenticationLimits.SignInLockMinutes).TotalSeconds;
            }

            return Task.FromResult(LockSeconds);
        }

        /// <summary>Forgets the wrong passwords.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>A completed task.</returns>
        public Task ClearSignInFailuresAsync(string email)
        {
            FailureCount = 0;
            FailuresCleared = true;
            return Task.CompletedTask;
        }

        /// <summary>Records the password and returns the configured look-up, with PasswordMatches set as the procedure would set it.</summary>
        /// <param name="email">Ignored.</param>
        /// <param name="password">The typed password.</param>
        /// <returns>The configured look-up.</returns>
        public Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password)
        {
            SignInPassword = password;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            Lookup.Account?.PasswordMatches = AccountPassword is not null && string.Equals(AccountPassword, password, StringComparison.Ordinal);

            return Task.FromResult(Lookup);
        }

        /// <summary>Records the role and returns the configured look-up.</summary>
        /// <param name="userId">Ignored.</param>
        /// <param name="roleId">The role asked for.</param>
        /// <returns>The configured look-up.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync(int userId, int roleId)
        {
            RequestedRoleId = roleId;
            RequestedUserId = userId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Lookup);
        }

        /// <summary>Returns the access right configured for the page, or the general one.</summary>
        /// <param name="featureId">The page asked for.</param>
        /// <returns>The configured access right.</returns>
        public Task<int> GetAccessRightAsync(int featureId)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(RightsByFeature.GetValueOrDefault(featureId, AccessRight));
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

        /// <summary>Gets the cut-off passed to SetTokenCutoffAsync; null when it was not called.</summary>
        public DateTime? TokenCutoff { get; private set; }

        /// <summary>Records the cut-off.</summary>
        /// <param name="validFromUtc">The cut-off.</param>
        /// <returns>One.</returns>
        public Task<int> SetTokenCutoffAsync(DateTime validFromUtc)
        {
            TokenCutoff = validFromUtc;
            return Task.FromResult(1);
        }

        /// <summary>Gets the user id of the last GetAccountByIdAsync call.</summary>
        public int RequestedUserId { get; private set; }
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
    /// The user contexts the service tests use.
    /// </summary>
    public static class TestUsers
    {
        /// <summary>A signed-in user of parish 12 in diocese 1 with role 1.</summary>
        /// <returns>The user context.</returns>
        public static UserContextData SignedIn()
        {
            return new UserContextData { UserId = 7, DioceseId = 1, ParishId = 12, RoleId = 1 };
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
