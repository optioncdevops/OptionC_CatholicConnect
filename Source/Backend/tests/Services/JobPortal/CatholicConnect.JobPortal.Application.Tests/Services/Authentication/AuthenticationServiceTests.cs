namespace CatholicConnect.JobPortal.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Hand-written fake of IAuthenticationRepository: answers what a test sets and records what it was given.
    /// </summary>
    public sealed class FakeAuthenticationRepository: IAuthenticationRepository
    {
        /// <summary>Gets or sets the accounts the sync answers.</summary>
        public List<AccountResult> Synced { get; set; } = [];

        /// <summary>Gets or sets the accounts of the same CFR user as the token's account.</summary>
        public List<AccountResult> Sharing { get; set; } = [];

        /// <summary>Gets or sets the account read by id.</summary>
        public AccountResult? ById { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the CFR user id the sync received.</summary>
        public Guid? SyncedCfrUserId { get; private set; }

        /// <summary>Gets the account id last read.</summary>
        public int? ReadAccountId { get; private set; }

        /// <summary>Answers the configured account.</summary>
        /// <param name="accountId">The account id.</param>
        /// <returns>The configured account.</returns>
        public Task<AccountResult?> GetAccountByIdAsync(int accountId)
        {
            ReadAccountId = accountId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ById);
        }

        /// <summary>Answers the configured accounts of the same CFR user.</summary>
        /// <param name="accountId">The account id.</param>
        /// <returns>The configured accounts.</returns>
        public Task<List<AccountResult>> GetAccountsSharingEmailAsync(int accountId)
        {
            ReadAccountId = accountId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Sharing);
        }

        /// <summary>Records the sync and answers the configured accounts.</summary>
        /// <param name="cfrUserId">The CFR user id.</param>
        /// <returns>The configured accounts.</returns>
        public Task<List<AccountResult>> SyncAccountsAsync(Guid cfrUserId)
        {
            SyncedCfrUserId = cfrUserId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Synced);
        }
    }

    /// <summary>
    /// Hand-written fake of ISmtpMailService: it records the mails the service asks for and never sends one.
    /// </summary>
    public sealed class FakeSmtpMailService: ISmtpMailService
    {
        /// <summary>Gets or sets the answer of SendMailAsync (false stands for "mail is off or the send failed").</summary>
        public bool Sent { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether SendMailAsync throws.</summary>
        public bool Throws { get; set; }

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
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Sent);
        }
    }

    /// <summary>
    /// Hand-written fake of IJwtTokenGenerator: a token naming the account id, or none when the account has no session start (an ended session).
    /// </summary>
    public sealed class FakeJwtTokenGenerator: IJwtTokenGenerator
    {
        /// <summary>Gets the sign-in method of the last token asked for.</summary>
        public JobPortalSignInMethod? LastMethod { get; private set; }

        /// <summary>Returns a token naming the account, or null when the account has no session start.</summary>
        /// <param name="account">The account.</param>
        /// <param name="method">How the session was opened (recorded).</param>
        /// <returns>The token, or null.</returns>
        public TokenResult? CreateToken(AccountResult account, JobPortalSignInMethod method)
        {
            ArgumentNullException.ThrowIfNull(account);
            LastMethod = method;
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
    /// Tests for <see cref="AuthenticationService"/>: only a CFR user that CFR proves and that has a live CFR place signs a person in (found by the CFR user id,
    /// never the e-mail); the account switch reaches only the accounts of the same person; the session is re-read from the database.
    /// </summary>
    public class AuthenticationServiceTests
    {
        /// <summary>The fake repository of the test.</summary>
        private readonly FakeAuthenticationRepository _repository = new();

        /// <summary>The fake CFR client of the test, answering a valid exchange by default.</summary>
        private readonly FakeCfrLaunchClient _client = new() { Answer = new CfrLaunchExchangeResult { CfrUserId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"), Email = " seeker@example.org ", Token = "cfr-token", ProductId = Guid.Parse("11111111-2222-3333-4444-555555555555") } };

        /// <summary>The signed-in user of the test: Job Portal account 7, in a session opened by a CFR launch.</summary>
        private readonly UserContextData _user = new() { UserId = 7, SignInMethod = (int)JobPortalSignInMethod.CfrLaunch };

        /// <summary>The fake token generator of the test.</summary>
        private readonly FakeJwtTokenGenerator _tokens = new();

        /// <summary>Creates the service under test with the fakes of the test.</summary>
        /// <returns>The service.</returns>
        private AuthenticationService Service()
        {
            return new AuthenticationService(_repository, _tokens, _client, _user, NullLogger<AuthenticationService>.Instance);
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
            Assert.Equal(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"), _repository.SyncedCfrUserId);
            Assert.Equal(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"), data.CfrUserId);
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
            Assert.Null(_repository.SyncedCfrUserId);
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
        public async Task AuthenticateLaunchAsync_EmailOfAnotherShape_StillFindsThePersonByTheCfrUserId()
        {
            _client.Answer!.Email = "seeker@ex\uFF41mple.org";
            _repository.Synced = [Account(7)];

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"), _repository.SyncedCfrUserId);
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
        public async Task ChooseAccountAsync_AnAccountOfTheSamePerson_IssuesATokenForIt()
        {
            _repository.Sharing = [Account(7), Account(8, 4)];

            var result = await Service().ChooseAccountAsync(new ChooseAccountDTO { AccountId = 8 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.AccountChanged, result.StatusMessage);
            var data = Assert.IsType<SignInResult>(result.ResultData);
            Assert.Equal("token-8", data.Token);
            Assert.Equal(7, _repository.ReadAccountId);
            Assert.Equal(JobPortalSignInMethod.CfrLaunch, _tokens.LastMethod);
        }

        [Fact]
        public async Task ChooseAccountAsync_TokenWithoutTheMethodClaim_ReachesOnlyItsOwnAccount()
        {
            _user.SignInMethod = 0;
            _repository.Sharing = [Account(7), Account(8)];

            var result = await Service().ChooseAccountAsync(new ChooseAccountDTO { AccountId = 8 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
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
        public async Task GetAccountsAsync_TokenWithoutTheMethodClaim_ReturnsOnlyItsOwnAccount()
        {
            _user.SignInMethod = 0;
            _repository.Sharing = [Account(8, (int)JobPortalRole.OrganizationPoster), Account(7)];

            var result = await Service().GetAccountsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(7, Assert.Single(Assert.IsType<List<AccountResult>>(result.ResultData)).AccountId);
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

        [Theory]
        [InlineData(JobPortalRole.DiocesePoster)]
        [InlineData(JobPortalRole.ParishPoster)]
        [InlineData(JobPortalRole.OrganizationPoster)]
        public async Task CheckPosterAccessAsync_Poster_ReturnsSuccessForTheTokenAccount(JobPortalRole role)
        {
            _repository.ById = Account(7, (int)role);

            var result = await Service().CheckPosterAccessAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(7, _repository.ReadAccountId);
        }

        [Theory]
        [InlineData(JobPortalRole.None)]
        [InlineData(JobPortalRole.JobSeeker)]
        public async Task CheckPosterAccessAsync_NotAPoster_ReturnsForbidden(JobPortalRole role)
        {
            _repository.ById = Account(7, (int)role);

            var result = await Service().CheckPosterAccessAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(JobPortalMessages.PosterOnly, result.StatusMessage);
        }

        [Fact]
        public async Task CheckPosterAccessAsync_AccountInactive_ReturnsUnAuthorized()
        {
            var result = await Service().CheckPosterAccessAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.AccountInactive, result.StatusMessage);
            Assert.Equal(7, _repository.ReadAccountId);
        }

        [Fact]
        public async Task CheckPosterAccessAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CheckPosterAccessAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task CheckSeekerAccessAsync_Seeker_ReturnsSuccessForTheTokenAccount()
        {
            _repository.ById = Account(7, (int)JobPortalRole.JobSeeker);

            var result = await Service().CheckSeekerAccessAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(7, _repository.ReadAccountId);
        }

        [Theory]
        [InlineData(JobPortalRole.None)]
        [InlineData(JobPortalRole.DiocesePoster)]
        [InlineData(JobPortalRole.ParishPoster)]
        [InlineData(JobPortalRole.OrganizationPoster)]
        public async Task CheckSeekerAccessAsync_NotASeeker_ReturnsForbidden(JobPortalRole role)
        {
            _repository.ById = Account(7, (int)role);

            var result = await Service().CheckSeekerAccessAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(JobPortalMessages.SeekerOnly, result.StatusMessage);
        }

        [Fact]
        public async Task CheckSeekerAccessAsync_AccountInactive_ReturnsUnAuthorized()
        {
            var result = await Service().CheckSeekerAccessAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.AccountInactive, result.StatusMessage);
        }

        [Fact]
        public async Task CheckSeekerAccessAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CheckSeekerAccessAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
