namespace CatholicConnect.JobPortal.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Hand-written fake of IAuthenticationRepository: answers what a test sets and records what it was given.
    /// </summary>
    public sealed class FakeAuthenticationRepository: IAuthenticationRepository
    {
        /// <summary>Gets or sets the organization users of the e-mail.</summary>
        public List<OrganizationUserResult> OrganizationUsers { get; set; } = [];

        /// <summary>Gets or sets the accounts the sync answers.</summary>
        public List<AccountResult> Synced { get; set; } = [];

        /// <summary>Gets or sets the accounts sharing the e-mail of the token's account.</summary>
        public List<AccountResult> Sharing { get; set; } = [];

        /// <summary>Gets or sets the account read by id.</summary>
        public AccountResult? ById { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the e-mail the sync received.</summary>
        public string? SyncedEmail { get; private set; }

        /// <summary>Gets the JSON the sync received.</summary>
        public string? SyncedJson { get; private set; }

        /// <summary>Gets the account id last read.</summary>
        public int? ReadAccountId { get; private set; }

        /// <summary>Answers the configured organization users.</summary>
        /// <param name="email">The e-mail.</param>
        /// <returns>The configured users.</returns>
        public Task<List<OrganizationUserResult>> GetOrganizationUsersAsync(string email)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(OrganizationUsers);
        }

        /// <summary>Answers the configured account.</summary>
        /// <param name="accountId">The account id.</param>
        /// <returns>The configured account.</returns>
        public Task<AccountResult?> GetAccountByIdAsync(int accountId)
        {
            ReadAccountId = accountId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ById);
        }

        /// <summary>Answers the configured accounts sharing the e-mail.</summary>
        /// <param name="accountId">The account id.</param>
        /// <returns>The configured accounts.</returns>
        public Task<List<AccountResult>> GetAccountsSharingEmailAsync(int accountId)
        {
            ReadAccountId = accountId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Sharing);
        }

        /// <summary>Records the sync and answers the configured accounts.</summary>
        /// <param name="email">The e-mail.</param>
        /// <param name="organizationUsersJson">The organization users as JSON.</param>
        /// <returns>The configured accounts.</returns>
        public Task<List<AccountResult>> SyncAccountsAsync(string email, string organizationUsersJson)
        {
            SyncedEmail = email;
            SyncedJson = organizationUsersJson;
            return Task.FromResult(Synced);
        }
    }

    /// <summary>
    /// Hand-written fake of IJwtTokenGenerator: a token naming the account id, or none when the account has no session start (an ended session).
    /// </summary>
    public sealed class FakeJwtTokenGenerator: IJwtTokenGenerator
    {
        /// <summary>Returns a token naming the account, or null when the account has no session start.</summary>
        /// <param name="account">The account.</param>
        /// <returns>The token, or null.</returns>
        public TokenResult? CreateToken(AccountResult account)
        {
            ArgumentNullException.ThrowIfNull(account);
            return account.SessionStartedAt is null ? null : new TokenResult { Token = "token-" + account.AccountId, ExpiresAt = DateTime.UtcNow.AddHours(1) };
        }
    }

    /// <summary>
    /// Hand-written fake of ICfrLaunchClient: answers the exchange a test sets.
    /// </summary>
    public sealed class FakeCfrLaunchClient: ICfrLaunchClient
    {
        /// <summary>Gets or sets the answer of the exchange (null = CFR refused the code).</summary>
        public CfrLaunchExchangeResult? Answer { get; set; }

        /// <summary>Gets the code of the last exchange.</summary>
        public string? LastCode { get; private set; }

        /// <summary>Records the exchange.</summary>
        /// <param name="code">The one-time code.</param>
        /// <returns>The configured answer.</returns>
        public Task<CfrLaunchExchangeResult?> ExchangeCodeAsync(string code)
        {
            LastCode = code;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="AuthenticationService"/>: only an e-mail CFR proves and that belongs to an account of our system signs a person in; the account switch
    /// reaches only the accounts of the same e-mail; the session is re-read from the database.
    /// </summary>
    public class AuthenticationServiceTests
    {
        /// <summary>The fake repository of the test.</summary>
        private readonly FakeAuthenticationRepository _repository = new();

        /// <summary>The fake CFR client of the test, answering a valid exchange by default.</summary>
        private readonly FakeCfrLaunchClient _client = new() { Answer = new CfrLaunchExchangeResult { CfrUserId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"), Email = " seeker@example.org ", Token = "cfr-token", ProductId = Guid.Parse("11111111-2222-3333-4444-555555555555") } };

        /// <summary>The signed-in user of the test: Job Portal account 7.</summary>
        private readonly UserContextData _user = new() { UserId = 7 };

        /// <summary>Creates the service under test with the fakes of the test.</summary>
        /// <returns>The service.</returns>
        private AuthenticationService Service()
        {
            return new AuthenticationService(_repository, new FakeJwtTokenGenerator(), _client, _user, NullLogger<AuthenticationService>.Instance);
        }

        /// <summary>Creates an account of the test e-mail whose session has started.</summary>
        /// <param name="id">The account id.</param>
        /// <param name="role">The portal role (1 Job Seeker by default).</param>
        /// <returns>The account.</returns>
        private static AccountResult Account(int id, int role = 1)
        {
            return new AccountResult { AccountId = id, Email = "seeker@example.org", FirstName = "First", LastName = "Last", PortalRole = role, SessionStartedAt = DateTime.UtcNow };
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_OneAccount_SignsInWithTheCfrValues()
        {
            _repository.Synced = [Account(7)];
            _repository.OrganizationUsers = [new OrganizationUserResult { SourceId = 3, RoleId = 2, OrganizationId = 9 }];

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = " abc " });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.SignedInSuccessfully, result.StatusMessage);
            var data = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.Equal("token-7", data.Token);
            Assert.False(data.RequiresChoice);
            Assert.Equal(7, data.Account.AccountId);
            Assert.Equal("seeker@example.org", data.CfrEmail);
            Assert.Equal("cfr-token", data.CfrLaunchToken);
            Assert.Equal("abc", _client.LastCode);
            Assert.Equal("seeker@example.org", _repository.SyncedEmail);
            Assert.Contains("\"OrganizationId\":9", _repository.SyncedJson, StringComparison.Ordinal);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_SeveralAccounts_SignsInWithTheFirstAndAsksForAChoice()
        {
            _repository.Synced = [Account(8, 4), Account(7)];

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.ChooseAccount, result.StatusMessage);
            var data = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.True(data.RequiresChoice);
            Assert.Equal(8, data.Account.AccountId);
            Assert.Equal(2, data.Accounts.Count);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_CfrRefusesTheCode_ReturnsUnAuthorizedAndTouchesNoAccount()
        {
            _client.Answer = null;

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.LaunchFailed, result.StatusMessage);
            Assert.Null(_repository.SyncedEmail);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_NoAccountInOurSystem_ReturnsForbiddenWithoutAToken()
        {
            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(JobPortalMessages.LaunchNoAccount, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_NoSessionStarted_ReturnsUnAuthorizedWithoutAToken()
        {
            var account = Account(7);
            account.SessionStartedAt = null;
            _repository.Synced = [account];

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.SessionEnded, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_EmailWithANonAsciiCharacter_ReturnsForbiddenWithoutALookup()
        {
            _client.Answer!.Email = "seeker@ex\uFF41mple.org";

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(JobPortalMessages.LaunchNoAccount, result.StatusMessage);
            Assert.Null(_repository.SyncedEmail);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_EmailLongerThanAnyAccount_ReturnsForbiddenWithoutALookup()
        {
            _client.Answer!.Email = new string('a', AuthenticationLimits.EmailMaxLength) + "@x.org";

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Null(_repository.SyncedEmail);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task ChooseAccountAsync_AnAccountOfTheSameEmail_IssuesATokenForIt()
        {
            _repository.Sharing = [Account(7), Account(8, 4)];

            var result = await Service().ChooseAccountAsync(new ChooseAccountDTO { AccountId = 8 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.AccountChanged, result.StatusMessage);
            var data = Assert.IsType<SignInResult>(result.ResultData);
            Assert.Equal("token-8", data.Token);
            Assert.Equal(7, _repository.ReadAccountId);
        }

        [Fact]
        public async Task ChooseAccountAsync_SessionEnded_ReturnsUnAuthorizedWithoutAToken()
        {
            var chosen = Account(8, 4);
            chosen.SessionStartedAt = null;
            _repository.Sharing = [Account(7), chosen];

            var result = await Service().ChooseAccountAsync(new ChooseAccountDTO { AccountId = 8 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.SessionEnded, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ChooseAccountAsync_AnAccountOfAnotherPerson_ReturnsNotFoundWithoutAToken()
        {
            _repository.Sharing = [Account(7)];

            var result = await Service().ChooseAccountAsync(new ChooseAccountDTO { AccountId = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(JobPortalMessages.AccountNotFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ChooseAccountAsync_TokenAccountInactive_ReturnsUnAuthorized()
        {
            var result = await Service().ChooseAccountAsync(new ChooseAccountDTO { AccountId = 7 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.AccountInactive, result.StatusMessage);
        }

        [Fact]
        public async Task ChooseAccountAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ChooseAccountAsync(new ChooseAccountDTO { AccountId = 7 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetSessionAsync_ActiveAccount_ReturnsItReadByTheTokenAccountId()
        {
            _repository.ById = Account(7);

            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.ById, result.ResultData);
            Assert.Equal(7, _repository.ReadAccountId);
        }

        [Fact]
        public async Task GetSessionAsync_AccountInactive_ReturnsUnAuthorized()
        {
            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.AccountInactive, result.StatusMessage);
        }

        [Fact]
        public async Task GetSessionAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetAccountsAsync_Accounts_ReturnsThem()
        {
            _repository.Sharing = [Account(7), Account(8)];

            var result = await Service().GetAccountsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(2, Assert.IsType<List<AccountResult>>(result.ResultData).Count);
        }

        [Fact]
        public async Task GetAccountsAsync_AccountInactive_ReturnsUnAuthorized()
        {
            var result = await Service().GetAccountsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.AccountInactive, result.StatusMessage);
        }

        [Fact]
        public async Task GetAccountsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAccountsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
