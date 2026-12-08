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

        /// <summary>Gets or sets the outcome of the password check (a PasswordSignInOutcome value).</summary>
        public int PasswordOutcome { get; set; } = (int)PasswordSignInOutcome.Matched;

        /// <summary>Gets the body the password check received.</summary>
        public PasswordSignInDTO? CheckedInput { get; private set; }

        /// <summary>Gets or sets the dbo.UserDetails id the password check answers with a match.</summary>
        public int? PasswordUserId { get; set; } = 3;

        /// <summary>Gets or sets the account the password sync answers (null = the user may not sign in).</summary>
        public AccountResult? PasswordAccount { get; set; }

        /// <summary>Gets the user id the password sync received.</summary>
        public int? SyncedUserId { get; private set; }

        /// <summary>Gets or sets the user a reset token is made for (null = no live user or the request limit).</summary>
        public PasswordResetUserResult? ResetUser { get; set; }

        /// <summary>Gets the e-mail a reset token was asked for.</summary>
        public string? ResetEmail { get; private set; }

        /// <summary>Gets the token hash the reset-token request received.</summary>
        public string? CreatedHash { get; private set; }

        /// <summary>Gets or sets the answer of the reset (1 replaced, 0 refused).</summary>
        public int ResetRows { get; set; } = 1;

        /// <summary>Gets the token hash the reset received.</summary>
        public string? ResetHash { get; private set; }

        /// <summary>Gets the new password the reset received.</summary>
        public string? ResetPassword { get; private set; }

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

        /// <summary>Records the password check and answers the configured outcome.</summary>
        /// <param name="input">The e-mail and the password.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PasswordCheckResult> CheckPasswordAsync(PasswordSignInDTO input)
        {
            CheckedInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PasswordCheckResult { Outcome = PasswordOutcome, UserId = PasswordOutcome == (int)PasswordSignInOutcome.Matched ? PasswordUserId : null });
        }

        /// <summary>Records the password sync and answers the configured account.</summary>
        /// <param name="userId">The dbo.UserDetails id.</param>
        /// <returns>The configured account.</returns>
        public Task<AccountResult?> SyncPasswordAccountAsync(int userId)
        {
            SyncedUserId = userId;
            return Task.FromResult(PasswordAccount);
        }

        /// <summary>Records the reset-token request and answers the configured user.</summary>
        /// <param name="email">The e-mail.</param>
        /// <param name="tokenHash">The token hash.</param>
        /// <returns>The configured user.</returns>
        public Task<PasswordResetUserResult?> CreateResetTokenAsync(string email, string tokenHash)
        {
            ResetEmail = email;
            CreatedHash = tokenHash;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ResetUser);
        }

        /// <summary>Records the reset and answers the configured rows.</summary>
        /// <param name="tokenHash">The token hash.</param>
        /// <param name="newPassword">The new password.</param>
        /// <returns>The configured rows.</returns>
        public Task<int> ResetPasswordAsync(string tokenHash, string newPassword)
        {
            ResetHash = tokenHash;
            ResetPassword = newPassword;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ResetRows);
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
    /// Tests for <see cref="AuthenticationService"/>: only an e-mail CFR proves and that belongs to an account of our system signs a person in; the account switch
    /// reaches only the accounts of the same e-mail; the session is re-read from the database.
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

        /// <summary>The fake mail service of the test.</summary>
        private readonly FakeSmtpMailService _mail = new();

        /// <summary>Creates the service under test with the fakes of the test.</summary>
        /// <param name="resetUrl">The PasswordReset:ResetUrl setting.</param>
        /// <param name="environment">The host environment name.</param>
        /// <returns>The service.</returns>
        private AuthenticationService Service(string resetUrl = "https://jobs.example.org/reset-password", string environment = "Production")
        {
            var host = new HostingEnvironment { EnvironmentName = environment };
            return new AuthenticationService(_repository, _tokens, _client, _mail, Options.Create(new PasswordResetSetting { ResetUrl = resetUrl }), host, _user, NullLogger<AuthenticationService>.Instance);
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
            Assert.Equal(JobPortalSignInMethod.CfrLaunch, _tokens.LastMethod);
        }

        [Fact]
        public async Task ChooseAccountAsync_PasswordSession_AnotherAccountOfTheEmail_ReturnsNotFoundWithoutAToken()
        {
            _user.SignInMethod = (int)JobPortalSignInMethod.Password;
            _repository.Sharing = [Account(7), Account(8, (int)JobPortalRole.OrganizationPoster)];

            var result = await Service().ChooseAccountAsync(new ChooseAccountDTO { AccountId = 8 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(JobPortalMessages.AccountNotFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_tokens.LastMethod);
        }

        [Fact]
        public async Task ChooseAccountAsync_PasswordSession_OwnAccount_KeepsThePasswordMethod()
        {
            _user.SignInMethod = (int)JobPortalSignInMethod.Password;
            _repository.Sharing = [Account(7), Account(8)];

            var result = await Service().ChooseAccountAsync(new ChooseAccountDTO { AccountId = 7 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalSignInMethod.Password, _tokens.LastMethod);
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
        public async Task GetAccountsAsync_PasswordSession_ReturnsOnlyItsOwnAccount()
        {
            _user.SignInMethod = (int)JobPortalSignInMethod.Password;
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

        [Fact]
        public async Task SignInAsync_RightPassword_SignsInTheUsersOwnAccountAsAPasswordSession()
        {
            _repository.PasswordAccount = Account(7);

            var result = await Service().SignInAsync(new PasswordSignInDTO { Email = " seeker@example.org ", Password = " Pass#1 " });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.SignedInSuccessfully, result.StatusMessage);
            var data = Assert.IsType<PasswordSignInResult>(result.ResultData);
            Assert.Equal("token-7", data.Token);
            Assert.False(data.RequiresChoice);
            Assert.Equal(7, Assert.Single(data.Accounts).AccountId);
            Assert.Equal("seeker@example.org", _repository.CheckedInput!.Email);
            Assert.Equal(" Pass#1 ", _repository.CheckedInput.Password);
            Assert.Equal(3, _repository.SyncedUserId);
            Assert.Equal(JobPortalSignInMethod.Password, _tokens.LastMethod);
        }

        [Fact]
        public async Task SignInAsync_RightPassword_NeverReachesTheOtherAccountsOfTheEmail()
        {
            _repository.PasswordAccount = Account(7);
            _repository.Synced = [Account(9, (int)JobPortalRole.OrganizationPoster), Account(7)];
            _repository.OrganizationUsers = [new OrganizationUserResult { SourceId = 4, FirstName = "Org" }];

            var result = await Service().SignInAsync(new PasswordSignInDTO { Email = "seeker@example.org", Password = "Pass#1" });

            var data = Assert.IsType<PasswordSignInResult>(result.ResultData);
            Assert.False(data.RequiresChoice);
            Assert.Equal(7, data.Account.AccountId);
            Assert.Single(data.Accounts);
            Assert.Null(_repository.SyncedEmail);
        }

        [Fact]
        public async Task SignInAsync_MatchWithoutAUserId_ReturnsTheRefusalWithoutASync()
        {
            _repository.PasswordUserId = null;
            _repository.PasswordAccount = Account(7);

            var result = await Service().SignInAsync(new PasswordSignInDTO { Email = "seeker@example.org", Password = "Pass#1" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.SignInFailed, result.StatusMessage);
            Assert.Null(_repository.SyncedUserId);
        }

        [Fact]
        public async Task SignInAsync_WrongPassword_ReturnsTheOneRefusalWithoutASync()
        {
            _repository.PasswordOutcome = (int)PasswordSignInOutcome.Refused;

            var result = await Service().SignInAsync(new PasswordSignInDTO { Email = "seeker@example.org", Password = "Wrong#1" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.SignInFailed, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.SyncedUserId);
        }

        [Fact]
        public async Task SignInAsync_EmailLocked_ReturnsTheLockTextWithoutASync()
        {
            _repository.PasswordOutcome = (int)PasswordSignInOutcome.Locked;

            var result = await Service().SignInAsync(new PasswordSignInDTO { Email = "seeker@example.org", Password = "Pass#1" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(string.Format(CultureInfo.InvariantCulture, JobPortalMessages.SignInLocked, SignInLimits.LockMinutes), result.StatusMessage);
            Assert.Contains("15 minutes", result.StatusMessage, StringComparison.Ordinal);
            Assert.Null(_repository.SyncedUserId);
        }

        [Fact]
        public async Task SignInAsync_RightPasswordButNoJobPortalAccount_ReturnsTheSameTextAsAWrongPassword()
        {
            _repository.PasswordAccount = null;

            var result = await Service().SignInAsync(new PasswordSignInDTO { Email = "seeker@example.org", Password = "Pass#1" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.SignInFailed, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SignInAsync_NoSessionStarted_ReturnsUnAuthorizedWithoutAToken()
        {
            _repository.PasswordAccount = new AccountResult { AccountId = 7, Email = "seeker@example.org", PortalRole = 1 };

            var result = await Service().SignInAsync(new PasswordSignInDTO { Email = "seeker@example.org", Password = "Pass#1" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.SessionEnded, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SignInAsync_EmailWithANonAsciiCharacter_ReturnsTheRefusalWithoutALookup()
        {
            var result = await Service().SignInAsync(new PasswordSignInDTO { Email = "seek\u0435r@example.org", Password = "Pass#1" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(JobPortalMessages.SignInFailed, result.StatusMessage);
            Assert.Null(_repository.CheckedInput);
        }

        [Fact]
        public async Task SignInAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SignInAsync(new PasswordSignInDTO { Email = "seeker@example.org", Password = "Pass#1" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task ForgotPasswordAsync_LiveUser_MailsALinkWhoseTokenMatchesTheStoredHash()
        {
            _repository.ResetUser = new PasswordResetUserResult { UserId = 3, FirstName = "Ann", Email = "ann@example.org" };

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = " ann@example.org " });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Equal("ann@example.org", _repository.ResetEmail);
            Assert.Equal(1, _mail.Mails);
            Assert.Equal("ann@example.org", _mail.To);
            Assert.Contains(JobPortalMailContents.ProductName, _mail.Subject, StringComparison.Ordinal);
            int start = _mail.Body!.IndexOf("token=", StringComparison.Ordinal) + "token=".Length;
            string token = _mail.Body.Substring(start, PasswordResetLimits.TokenByteLength * 2);
            Assert.Equal(HashEncryption.Sha256Hex(token), _repository.CreatedHash);
            Assert.DoesNotContain(token, _repository.CreatedHash, StringComparison.Ordinal);
            Assert.Contains("https://jobs.example.org/reset-password#token=" + token, _mail.Body, StringComparison.Ordinal);
            Assert.DoesNotContain("?token=", _mail.Body, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ForgotPasswordAsync_UnknownEmail_TakesAtLeastTheMinimumAnswerTime()
        {
            var watch = Stopwatch.StartNew();

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "nobody@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.True(watch.ElapsedMilliseconds >= PasswordResetLimits.MinimumAnswerMilliseconds - 20, "The answer came back before the minimum answer time.");
        }

        [Fact]
        public async Task ForgotPasswordAsync_UnknownEmail_AnswersTheSameWithoutAMail()
        {
            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "nobody@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Equal(0, _mail.Mails);
        }

        [Fact]
        public async Task ForgotPasswordAsync_EmailWithANonAsciiCharacter_AnswersTheSameWithoutALookup()
        {
            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "\u0430nn@example.org" });

            Assert.Equal(JobPortalMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Null(_repository.ResetEmail);
        }

        [Fact]
        public async Task ForgotPasswordAsync_ResetUrlNotSet_AnswersTheSameWithoutAMail()
        {
            _repository.ResetUser = new PasswordResetUserResult { UserId = 3, FirstName = "Ann", Email = "ann@example.org" };

            var result = await Service(resetUrl: string.Empty).ForgotPasswordAsync(new ForgotPasswordDTO { Email = "ann@example.org" });

            Assert.Equal(JobPortalMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Equal(0, _mail.Mails);
        }

        [Fact]
        public async Task ForgotPasswordAsync_MailFails_StillAnswersTheSame()
        {
            _repository.ResetUser = new PasswordResetUserResult { UserId = 3, FirstName = "Ann", Email = "ann@example.org" };
            _mail.Throws = true;

            var result = await Service(environment: "Development").ForgotPasswordAsync(new ForgotPasswordDTO { Email = "ann@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.ForgotPasswordNeutral, result.StatusMessage);
        }

        [Fact]
        public async Task ForgotPasswordAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "ann@example.org" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task ResetPasswordAsync_ValidToken_ResetsWithTheHashOfTheTrimmedToken()
        {
            var result = await Service().ResetPasswordAsync(new ResetPasswordDTO { Token = " abc ", NewPassword = "New#Pass1" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.PasswordResetSuccessful, result.StatusMessage);
            Assert.Equal(HashEncryption.Sha256Hex("abc"), _repository.ResetHash);
            Assert.Equal("New#Pass1", _repository.ResetPassword);
        }

        [Fact]
        public async Task ResetPasswordAsync_UnknownUsedOrExpiredToken_ReturnsUnprocessableEntity()
        {
            _repository.ResetRows = 0;

            var result = await Service().ResetPasswordAsync(new ResetPasswordDTO { Token = "abc", NewPassword = "New#Pass1" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(JobPortalMessages.ResetLinkInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task ResetPasswordAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ResetPasswordAsync(new ResetPasswordDTO { Token = "abc", NewPassword = "New#Pass1" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
