namespace CatholicConnect.Institution.Application.Tests.Services
{
    /// <summary>
    /// A hand-written fake of IAuthenticationRepository: configurable rows per account and institution, recorded calls, and a switch that makes every call throw.
    /// </summary>
    public sealed class FakeAuthenticationRepository: IAuthenticationRepository
    {
        /// <summary>Gets or sets the account every account read answers (null = no account).</summary>
        public AccountCredentialResult? Account { get; set; }

        /// <summary>Gets the institutions of the account.</summary>
        public List<InstitutionOptionResult> Institutions { get; } = [];

        /// <summary>Gets the account in each institution, by institution id.</summary>
        public Dictionary<int, AccountInstitutionResult> Members { get; } = [];

        /// <summary>Gets or sets the id FindLaunchUserIdAsync answers.</summary>
        public int LaunchUserId { get; set; }

        /// <summary>Gets or sets the rows ChangePasswordAsync and SetPasswordAsync answer.</summary>
        public int Rows { get; set; } = 1;

        /// <summary>Gets or sets the account CreateResetTokenAsync answers.</summary>
        public ResetUserResult? ResetUser { get; set; }

        /// <summary>Gets the token hashes passed to CreateResetTokenAsync and SetPasswordAsync.</summary>
        public List<string> TokenHashes { get; } = [];

        /// <summary>Gets the sign-ins recorded (account, institution).</summary>
        public List<(int UserId, int InstitutionId)> SignIns { get; } = [];

        /// <summary>Gets the names of the methods called.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Records a call or throws.</summary>
        /// <param name="name">The method name.</param>
        public void Record(string name)
        {
            Calls.Add(name);
            if (Throws)
            {
                throw new InvalidOperationException("Test failure.");
            }
        }

        /// <summary>Answers the configured account.</summary>
        /// <param name="email">The e-mail.</param>
        /// <param name="password">The password.</param>
        /// <returns>The account.</returns>
        public Task<AccountCredentialResult?> GetAccountByEmailAsync(string email, string password)
        {
            Record(nameof(GetAccountByEmailAsync));
            return Task.FromResult(Account);
        }

        /// <summary>Answers the configured account.</summary>
        /// <param name="userId">The account.</param>
        /// <returns>The account.</returns>
        public Task<AccountCredentialResult?> GetAccountByIdAsync(int userId)
        {
            Record(nameof(GetAccountByIdAsync));
            return Task.FromResult(Account);
        }

        /// <summary>Answers the configured institutions.</summary>
        /// <param name="userId">The account.</param>
        /// <returns>The institutions.</returns>
        public Task<List<InstitutionOptionResult>> GetInstitutionsAsync(int userId)
        {
            Record(nameof(GetInstitutionsAsync));
            return Task.FromResult(Institutions);
        }

        /// <summary>Answers the configured member of the institution.</summary>
        /// <param name="userId">The account.</param>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The member, or null.</returns>
        public Task<AccountInstitutionResult?> GetAccountInInstitutionAsync(int userId, int institutionId)
        {
            Record(nameof(GetAccountInInstitutionAsync));
            return Task.FromResult(Members.TryGetValue(institutionId, out var member) ? member : null);
        }

        /// <summary>Answers the configured launch account.</summary>
        /// <param name="email">The e-mail.</param>
        /// <returns>The account id.</returns>
        public Task<int> FindLaunchUserIdAsync(string email)
        {
            Record(nameof(FindLaunchUserIdAsync));
            return Task.FromResult(LaunchUserId);
        }

        /// <summary>Records the sign-in.</summary>
        /// <param name="userId">The account.</param>
        /// <param name="institutionId">The institution.</param>
        /// <returns>1.</returns>
        public Task<int> RecordSignInAsync(int userId, int institutionId)
        {
            Record(nameof(RecordSignInAsync));
            SignIns.Add((userId, institutionId));
            return Task.FromResult(1);
        }

        /// <summary>Answers the configured rows.</summary>
        /// <param name="input">The passwords.</param>
        /// <returns>The rows.</returns>
        public Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            Record(nameof(ChangePasswordAsync));
            return Task.FromResult(Rows);
        }

        /// <summary>Records the hash and answers the configured account.</summary>
        /// <param name="email">The e-mail.</param>
        /// <param name="tokenHash">The hash.</param>
        /// <returns>The account to mail.</returns>
        public Task<ResetUserResult?> CreateResetTokenAsync(string email, string tokenHash)
        {
            Record(nameof(CreateResetTokenAsync));
            TokenHashes.Add(tokenHash);
            return Task.FromResult(ResetUser);
        }

        /// <summary>Records the hash and answers the configured rows.</summary>
        /// <param name="tokenHash">The hash.</param>
        /// <param name="newPassword">The password.</param>
        /// <returns>The rows.</returns>
        public Task<int> SetPasswordAsync(string tokenHash, string newPassword)
        {
            Record(nameof(SetPasswordAsync));
            TokenHashes.Add(tokenHash);
            return Task.FromResult(Rows);
        }
    }

    /// <summary>
    /// A hand-written fake of IMenuRepository.
    /// </summary>
    public sealed class FakeMenuRepository: IMenuRepository
    {
        /// <summary>Gets or sets the right GetAccessRightAsync answers.</summary>
        public int Right { get; set; } = (int)AccessRight.ReadWrite;

        /// <summary>Gets the menu GetMenuAsync answers.</summary>
        public List<MenuFeatureResult> Menu { get; } = [new MenuFeatureResult { FeatureId = 7, Title = "My Profile", Kind = 1, RoutePath = "/profile", AccessRight = 1 }];

        /// <summary>Gets the queries received.</summary>
        public List<MenuQueryDTO> Queries { get; } = [];

        /// <summary>Answers the configured right.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The right.</returns>
        public Task<int> GetAccessRightAsync(MenuQueryDTO query)
        {
            Queries.Add(query);
            return Task.FromResult(Right);
        }

        /// <summary>Answers the configured menu.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The menu.</returns>
        public Task<List<MenuFeatureResult>> GetMenuAsync(MenuQueryDTO query)
        {
            Queries.Add(query);
            return Task.FromResult(Menu);
        }
    }

    /// <summary>
    /// A hand-written fake of IProfileRepository.
    /// </summary>
    public sealed class FakeProfileRepository: IProfileRepository
    {
        /// <summary>Gets or sets the profile answered.</summary>
        public ProfileResult? Profile { get; set; } = new() { UserId = 52, FirstName = "Ada", LastName = "Lee", Email = "admin@example.org", PortalRole = 1, RoleName = "Institution Admin", InstitutionId = 14, InstitutionName = "St Mary School" };

        /// <summary>Gets or sets the rows UpdateProfileAsync answers.</summary>
        public int Rows { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Answers the configured profile.</summary>
        /// <returns>The profile.</returns>
        public Task<ProfileResult?> GetProfileAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Profile);
        }

        /// <summary>Answers the configured rows.</summary>
        /// <param name="input">The names.</param>
        /// <returns>The rows.</returns>
        public Task<int> UpdateProfileAsync(ProfileDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Rows);
        }
    }

    /// <summary>
    /// A fake token generator: answers a token that names the user, institution and role, and records the users it signed.
    /// </summary>
    public sealed class FakeTokenGenerator: IJwtTokenGenerator
    {
        /// <summary>Gets the users a token was made for.</summary>
        public List<SessionUserResult> Users { get; } = [];

        /// <summary>Records the user and answers a readable fake token.</summary>
        /// <param name="user">The user.</param>
        /// <returns>The fake token.</returns>
        public TokenResult CreateToken(SessionUserResult user)
        {
            ArgumentNullException.ThrowIfNull(user);
            Users.Add(user);
            return new TokenResult { Token = "token-" + user.UserId + "-" + user.InstitutionId + "-" + user.RoleId, ExpiresAt = DateTime.UtcNow.AddMinutes(30) };
        }
    }

    /// <summary>
    /// A hand-written fake of ISmtpMailService: records every mail and answers a configured send result, or throws.
    /// </summary>
    public sealed class FakeSmtpMailService: ISmtpMailService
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

    /// <summary>
    /// An IOptionsMonitor that always answers the same settings object.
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
    /// A hand-written fake of the DPCommon ICfrLaunchClient: answers a configured exchange, or throws.
    /// </summary>
    public sealed class FakeCfrLaunchClient: ICfrLaunchClient
    {
        /// <summary>Gets or sets the exchange answered (null = CFR refused the code).</summary>
        public CfrLaunchExchangeResult? Exchange { get; set; } = new() { CfrUserId = Guid.NewGuid(), Email = " admin@example.org ", Token = "cfr-token", ProductId = Guid.NewGuid() };

        /// <summary>Gets or sets a value indicating whether the call throws (CFR not configured).</summary>
        public bool Throws { get; set; }

        /// <summary>Answers the configured exchange, or throws.</summary>
        /// <param name="code">The code.</param>
        /// <returns>The exchange.</returns>
        public Task<CfrLaunchExchangeResult?> ExchangeCodeAsync(string code)
        {
            return Throws ? throw new InvalidOperationException("CFR launch is not configured.") : Task.FromResult(Exchange);
        }
    }

    /// <summary>
    /// The users and rows the service tests start from.
    /// </summary>
    public static class TestData
    {
        /// <summary>An active, unlocked account whose password matched.</summary>
        /// <returns>The account.</returns>
        public static AccountCredentialResult Account()
        {
            return new AccountCredentialResult { UserId = 52, FirstName = "Ada", LastName = "Lee", Email = "admin@example.org", PasswordMatches = true, IsActive = true, IsLocked = false };
        }

        /// <summary>An institution the account may open.</summary>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The option.</returns>
        public static InstitutionOptionResult Option(int institutionId)
        {
            return new InstitutionOptionResult { InstitutionId = institutionId, InstitutionName = "Institution " + institutionId, PortalRole = 1, RoleName = "Institution Admin" };
        }

        /// <summary>The active account in an institution.</summary>
        /// <param name="institutionId">The institution.</param>
        /// <param name="role">The portal role.</param>
        /// <returns>The member.</returns>
        public static AccountInstitutionResult Member(int institutionId, int role)
        {
            return new AccountInstitutionResult { UserId = 52, FirstName = "Ada", LastName = "Lee", Email = "admin@example.org", IsActive = true, PortalRole = role, InstitutionUserId = 300 + institutionId, InstitutionId = institutionId, InstitutionName = "Institution " + institutionId, InstitutionTypeId = 1, InstitutionTypeName = "Elementary School", DioceseName = "Diocese Of Example" };
        }

        /// <summary>The user context of an Institution token.</summary>
        /// <param name="institutionId">The institution of the token (0 = the choice token).</param>
        /// <param name="role">The role of the token.</param>
        /// <returns>The user context.</returns>
        public static UserContextData Token(int institutionId, int role)
        {
            return new UserContextData { UserId = 52, InstitutionId = institutionId, PortalRole = role };
        }
    }
}
