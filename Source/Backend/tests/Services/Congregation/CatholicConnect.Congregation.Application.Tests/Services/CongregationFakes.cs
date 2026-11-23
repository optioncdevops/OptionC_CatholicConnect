namespace CatholicConnect.Congregation.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of <see cref="IAuthenticationRepository"/>: it answers the configured account, row counts and reset user, and records what the service sent
    /// (only hashes, never a token).
    /// </summary>
    public sealed class FakeCongregationAuthenticationRepository: IAuthenticationRepository
    {
        /// <summary>Gets or sets the account both look-ups return, or null.</summary>
        public AccountCredentialResult? Account { get; set; }

        /// <summary>Gets or sets the rows ChangePasswordAsync answers.</summary>
        public int ChangeRows { get; set; } = 1;

        /// <summary>Gets or sets the rows ResetPasswordAsync answers.</summary>
        public int ResetRows { get; set; } = 1;

        /// <summary>Gets or sets the account CreateResetTokenAsync returns, or null.</summary>
        public ResetUserResult? ResetUser { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the e-mail of the last e-mail look-up.</summary>
        public string? LookedUpEmail { get; private set; }

        /// <summary>Gets the account of the last id look-up or sign-in record.</summary>
        public int LookedUpUserId { get; private set; }

        /// <summary>Gets the token hash of the last token call.</summary>
        public string? LastTokenHash { get; private set; }

        /// <summary>Records an e-mail look-up.</summary>
        /// <param name="email">The e-mail.</param>
        /// <param name="password">The password.</param>
        /// <returns>The configured account.</returns>
        public Task<AccountCredentialResult?> GetAccountByEmailAsync(string email, string password)
        {
            Calls.Add(nameof(GetAccountByEmailAsync));
            LookedUpEmail = email;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Account);
        }

        /// <summary>Records an id look-up.</summary>
        /// <param name="userId">The account.</param>
        /// <returns>The configured account.</returns>
        public Task<AccountCredentialResult?> GetAccountByIdAsync(int userId)
        {
            Calls.Add(nameof(GetAccountByIdAsync));
            LookedUpUserId = userId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Account);
        }

        /// <summary>Gets or sets the right GetAccessRightAsync answers (1 Read/Write by default).</summary>
        public int AccessRight { get; set; } = 1;

        /// <summary>Gets the feature of the last right look-up.</summary>
        public int CheckedFeatureId { get; private set; }

        /// <summary>Gets or sets the menu GetMenuAsync answers.</summary>
        public List<MenuFeatureResult> Menu { get; set; } = [new MenuFeatureResult { FeatureId = 1, Title = "Dashboard", Kind = 1, RoutePath = "/", AccessRight = 1 }];

        /// <summary>Records a right look-up.</summary>
        /// <param name="congregationId">The congregation.</param>
        /// <param name="portalRole">The portal role.</param>
        /// <param name="featureId">The feature.</param>
        /// <returns>The configured right.</returns>
        public Task<int> GetAccessRightAsync(int congregationId, int portalRole, int featureId)
        {
            Calls.Add(nameof(GetAccessRightAsync));
            CheckedFeatureId = featureId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AccessRight);
        }

        /// <summary>Records a menu look-up.</summary>
        /// <param name="congregationId">The congregation.</param>
        /// <param name="portalRole">The portal role.</param>
        /// <returns>The configured menu.</returns>
        public Task<List<MenuFeatureResult>> GetMenuAsync(int congregationId, int portalRole)
        {
            Calls.Add(nameof(GetMenuAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Menu);
        }

        /// <summary>Records a sign-in.</summary>
        /// <param name="userId">The account.</param>
        /// <returns>1.</returns>
        public Task<int> RecordSignInAsync(int userId)
        {
            Calls.Add(nameof(RecordSignInAsync));
            LookedUpUserId = userId;
            return Task.FromResult(1);
        }

        /// <summary>Records a password change.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured rows.</returns>
        public Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            Calls.Add(nameof(ChangePasswordAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ChangeRows);
        }

        /// <summary>Records a token request.</summary>
        /// <param name="email">The e-mail.</param>
        /// <param name="tokenHash">The hash.</param>
        /// <returns>The configured account.</returns>
        public Task<ResetUserResult?> CreateResetTokenAsync(string email, string tokenHash)
        {
            Calls.Add(nameof(CreateResetTokenAsync));
            LastTokenHash = tokenHash;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ResetUser);
        }

        /// <summary>Records a reset.</summary>
        /// <param name="tokenHash">The hash.</param>
        /// <param name="newPassword">The new password.</param>
        /// <returns>The configured rows.</returns>
        public Task<int> ResetPasswordAsync(string tokenHash, string newPassword)
        {
            Calls.Add(nameof(ResetPasswordAsync));
            LastTokenHash = tokenHash;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ResetRows);
        }
    }

    /// <summary>
    /// Hand-written fake of <see cref="IJwtTokenGenerator"/>: it records the account and answers a fixed token.
    /// </summary>
    public sealed class FakeCongregationTokenGenerator: IJwtTokenGenerator
    {
        /// <summary>Gets the account of the last call.</summary>
        public AccountResult? SignedAccount { get; private set; }

        /// <summary>Records the account and answers a fixed token.</summary>
        /// <param name="account">The account.</param>
        /// <returns>A fixed token.</returns>
        public TokenResult CreateToken(AccountResult account)
        {
            SignedAccount = account;
            return new TokenResult { Token = "congregation-token", ExpiresAt = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc) };
        }
    }

    /// <summary>
    /// Hand-written fake of <see cref="IDashboardRepository"/> and <see cref="IPresenceRepository"/> (the read-only screens of Congregation.usp_Portal_Manage): it answers
    /// configured values and counts the calls.
    /// </summary>
    public sealed class FakeCongregationPortalRepository: IDashboardRepository, IPresenceRepository
    {
        /// <summary>Gets or sets the presence GetPresenceByIdAsync returns, or null.</summary>
        public PresenceResult? Presence { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Answers fixed counts.</summary>
        /// <returns>The counts.</returns>
        public Task<DashboardResult> GetDashboardAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new DashboardResult { DioceseCount = 2, MemberCount = 5 });
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<PresenceListResult>> GetPresenceListAsync(PresenceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<PresenceListResult> { Items = [], TotalCount = 0, PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Answers the configured presence.</summary>
        /// <param name="id">The presence.</param>
        /// <returns>The presence or null.</returns>
        public Task<PresenceResult?> GetPresenceByIdAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Presence);
        }
    }

    /// <summary>
    /// Hand-written fake of <see cref="IUserRepository"/>: it answers configured outcomes and records what the service sent.
    /// </summary>
    public sealed class FakePortalUserRepository: IUserRepository
    {
        /// <summary>Gets or sets the outcome of every write.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the account GetUserByIdAsync returns, or null.</summary>
        public UserResult? User { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the starting password of the last invite.</summary>
        public string? InvitePassword { get; private set; }

        /// <summary>Gets the token hash of the last invite or reset.</summary>
        public string? LastTokenHash { get; private set; }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<UserResult>> GetUserListAsync(UserQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls.Add(nameof(GetUserListAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<UserResult> { Items = [], TotalCount = 0, PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Answers the configured account.</summary>
        /// <param name="id">The account.</param>
        /// <returns>The account or null.</returns>
        public Task<UserResult?> GetUserByIdAsync(int id)
        {
            Calls.Add(nameof(GetUserByIdAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(User);
        }

        /// <summary>Records an invite.</summary>
        /// <param name="input">The body.</param>
        /// <param name="password">The starting password.</param>
        /// <param name="tokenHash">The hash.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddUserAsync(UserBaseDTO input, string password, string tokenHash)
        {
            Calls.Add(nameof(AddUserAsync));
            InvitePassword = password;
            LastTokenHash = tokenHash;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records an update.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> UpdateUserAsync(UserDTO input)
        {
            Calls.Add(nameof(UpdateUserAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records a deactivation.</summary>
        /// <param name="id">The account.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> DeactivateUserAsync(int id)
        {
            Calls.Add(nameof(DeactivateUserAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records a reset.</summary>
        /// <param name="id">The account.</param>
        /// <param name="tokenHash">The hash.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> ResetUserPasswordAsync(int id, string tokenHash)
        {
            Calls.Add(nameof(ResetUserPasswordAsync));
            LastTokenHash = tokenHash;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// A fixed <see cref="IOptionsMonitor{TOptions}"/> of <see cref="PasswordResetSetting"/>: every named instance has the configured reset page.
    /// </summary>
    /// <param name="resetUrl">The reset page.</param>
    public sealed class FixedResetSettingMonitor(string resetUrl): IOptionsMonitor<PasswordResetSetting>
    {
        /// <summary>Gets the setting.</summary>
        public PasswordResetSetting CurrentValue => new() { ResetUrl = resetUrl };

        /// <summary>Gets the names asked for, in order.</summary>
        public List<string?> Names { get; } = [];

        /// <summary>Returns the setting and records the name.</summary>
        /// <param name="name">The instance name.</param>
        /// <returns>The setting.</returns>
        public PasswordResetSetting Get(string? name)
        {
            Names.Add(name);
            return CurrentValue;
        }

        /// <summary>Never notifies.</summary>
        /// <param name="listener">Unused.</param>
        /// <returns>Null.</returns>
        public IDisposable? OnChange(Action<PasswordResetSetting, string?> listener)
        {
            return null;
        }
    }
}
