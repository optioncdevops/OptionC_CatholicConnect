namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ISupportDataService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeSupportDataService: ISupportDataService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the identifier received by the last update.</summary>
        public int LastId { get; private set; }

        /// <summary>Records GetSupportDataListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSupportDataListAsync(SupportDataQueryDTO query)
        {
            Calls.Add(nameof(GetSupportDataListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSupportDataByIdAsync.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSupportDataByIdAsync(SupportDataKeyDTO key)
        {
            Calls.Add(nameof(GetSupportDataByIdAsync));
            LastArgument = key;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetCountryListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCountryListAsync(CountryQueryDTO query)
        {
            Calls.Add(nameof(GetCountryListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetStateListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStateListAsync(StateQueryDTO query)
        {
            Calls.Add(nameof(GetStateListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records AddSupportDataAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddSupportDataAsync(SupportDataDTO input)
        {
            Calls.Add(nameof(AddSupportDataAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UpdateSupportDataAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateSupportDataAsync(int id, SupportDataDTO input)
        {
            Calls.Add(nameof(UpdateSupportDataAsync));
            LastId = id;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records DeleteSupportDataAsync.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSupportDataAsync(SupportDataKeyDTO key)
        {
            Calls.Add(nameof(DeleteSupportDataAsync));
            LastArgument = key;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IAuthenticationRepository for the access tests: answers the right configured per feature (Deny when none) and records the
    /// features asked for.
    /// </summary>
    public sealed class FakeAccessRepository: IAuthenticationRepository
    {
        /// <summary>Gets the right of each feature id (a feature without an entry is Deny).</summary>
        public Dictionary<int, int> Rights { get; } = [];

        /// <summary>Gets the feature ids asked for, in order.</summary>
        public List<int> Asked { get; } = [];

        /// <summary>Not used by the access tests.</summary>
        /// <param name="email">Ignored.</param>
        /// <param name="password">Ignored.</param>
        /// <returns>An empty look-up.</returns>
        public Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password)
        {
            return Task.FromResult(new AccountLookupResult());
        }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="userId">Ignored.</param>
        /// <param name="roleId">Ignored.</param>
        /// <returns>An empty look-up.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync(int userId, int roleId)
        {
            return Task.FromResult(new AccountLookupResult());
        }

        /// <summary>Records the feature and answers its configured right.</summary>
        /// <param name="featureId">The feature.</param>
        /// <returns>The right, or Deny.</returns>
        public Task<int> GetAccessRightAsync(int featureId)
        {
            Asked.Add(featureId);
            return Task.FromResult(Rights.GetValueOrDefault(featureId, (int)AccessRight.Deny));
        }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Zero.</returns>
        public Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            return Task.FromResult(0);
        }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="validFromUtc">Ignored.</param>
        /// <returns>Zero.</returns>
        public Task<int> SetTokenCutoffAsync(DateTime validFromUtc)
        {
            return Task.FromResult(0);
        }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>Zero (not locked).</returns>
        public Task<int> GetSignInLockSecondsAsync(string email)
        {
            return Task.FromResult(0);
        }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>Zero (not locked).</returns>
        public Task<int> RecordSignInFailureAsync(string email)
        {
            return Task.FromResult(0);
        }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>A completed task.</returns>
        public Task ClearSignInFailuresAsync(string email)
        {
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Hand-written fake of IJwtTokenGenerator for the access tests (never called).
    /// </summary>
    public sealed class FakeTokenGenerator: IJwtTokenGenerator
    {
        /// <summary>Returns a fixed token.</summary>
        /// <param name="account">Ignored.</param>
        /// <returns>The fixed token.</returns>
        public TokenResult CreateToken(AccountBaseResult account)
        {
            return new TokenResult { Token = "token", ExpiresAt = DateTime.UnixEpoch };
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
