namespace CatholicConnect.Diocese.Application.Tests.Services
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

        /// <summary>Gets or sets the access right answered by GetAccessRightAsync.</summary>
        public int AccessRight { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the role asked for by the last GetAccountByIdAsync call.</summary>
        public int RequestedRoleId { get; private set; }

        /// <summary>Gets the password passed to the last GetAccountByEmailAsync call.</summary>
        public string? SignInPassword { get; private set; }

        /// <summary>Gets the input of the last ChangePasswordAsync call.</summary>
        public ChangePasswordDTO? PasswordChange { get; private set; }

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

        /// <summary>Returns the configured access right.</summary>
        /// <param name="featureId">Ignored.</param>
        /// <returns>The configured access right.</returns>
        public Task<int> GetAccessRightAsync(int featureId)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AccessRight);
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

        /// <summary>Gets or sets the account id ConsumeLoginTransferAsync answers (0 = the transfer is unknown, used, expired or for another portal).</summary>
        public int TransferUserId { get; set; }

        /// <summary>Gets the transfer id of the last ConsumeLoginTransferAsync call.</summary>
        public Guid? ConsumedTransferId { get; private set; }

        /// <summary>Gets the user id of the last GetAccountByIdAsync call.</summary>
        public int RequestedUserId { get; private set; }

        /// <summary>Records the consumption of a transfer.</summary>
        /// <param name="transferId">The transfer id.</param>
        /// <returns>The configured account id.</returns>
        public Task<int> ConsumeLoginTransferAsync(Guid transferId)
        {
            ConsumedTransferId = transferId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(TransferUserId);
        }

        /// <summary>Gets or sets the account id FindLaunchUserIdAsync answers (0 = no account matches).</summary>
        public int LaunchUserId { get; set; }

        /// <summary>Gets the e-mail of the last FindLaunchUserIdAsync call.</summary>
        public string? LaunchEmail { get; private set; }

        /// <summary>Records the look-up of a CFR launch account.</summary>
        /// <param name="email">The e-mail CFR proved.</param>
        /// <returns>The configured account id.</returns>
        public Task<int> FindLaunchUserIdAsync(string email)
        {
            LaunchEmail = email;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(LaunchUserId);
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
    /// Hand-written fake of IDioceseRepository.
    /// </summary>
    public sealed class FakeDioceseRepository: IDioceseRepository
    {
        /// <summary>Gets or sets the diocese answered by GetDioceseAsync.</summary>
        public DioceseResult? Diocese { get; set; }

        /// <summary>Gets or sets the status answered by UpdateDioceseAsync.</summary>
        public DioceseUpdateStatus UpdateStatus { get; set; } = DioceseUpdateStatus.Updated;

        /// <summary>Gets the history received by the last UpdateDioceseAsync.</summary>
        public string? ReceivedHistory { get; private set; }

        /// <summary>Gets the landline received by the last UpdateDioceseAsync.</summary>
        public string? ReceivedPhone { get; private set; }

        /// <summary>Gets the landline country code received by the last UpdateDioceseAsync.</summary>
        public string? ReceivedLandlineCountryCode { get; private set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Returns the configured diocese.</summary>
        /// <returns>The configured diocese.</returns>
        public Task<DioceseResult?> GetDioceseAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Diocese);
        }

        /// <summary>Returns empty lists.</summary>
        /// <returns>Empty lists.</returns>
        public Task<DioceseOptionsResult> GetDioceseOptionsAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new DioceseOptionsResult());
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="input">The input; its text is recorded.</param>
        /// <returns>The configured status.</returns>
        public Task<DioceseUpdateStatus> UpdateDioceseAsync(DioceseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            ReceivedHistory = input.History;
            ReceivedPhone = input.Phone;
            ReceivedLandlineCountryCode = input.LandlineCountryCode;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(UpdateStatus);
        }
    }

    /// <summary>
    /// Hand-written fake of IVicariateRepository.
    /// </summary>
    public sealed class FakeVicariateRepository: IVicariateRepository
    {
        /// <summary>Gets or sets the vicariate answered by GetVicariateByIdAsync.</summary>
        public VicariateResult? Vicariate { get; set; }

        /// <summary>Gets or sets the value answered by AddVicariateAsync (new id or negative status).</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the options answered by GetVicariateOptionsAsync (the vicars and the id format).</summary>
        public VicariateOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the status answered by UpdateVicariateAsync, AddParishesToVicariateAsync and DeleteVicariateAsync.</summary>
        public VicariateSaveStatus Status { get; set; } = VicariateSaveStatus.Done;

        /// <summary>Gets or sets the parishes answered by GetVicariateParishOptionsAsync.</summary>
        public List<VicariateParishOptionResult> ParishOptions { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<VicariateBaseResult>> GetVicariateListAsync(VicariateQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<VicariateBaseResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured vicariate.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured vicariate.</returns>
        public Task<VicariateResult?> GetVicariateByIdAsync(int id)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Vicariate);
        }

        /// <summary>Returns empty lists.</summary>
        /// <returns>Empty lists.</returns>
        public Task<VicariateOptionsResult> GetVicariateOptionsAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Returns the configured add result.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured add result.</returns>
        public Task<int> AddVicariateAsync(VicariateDTO input)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<VicariateSaveStatus> UpdateVicariateAsync(VicariateUpdateDTO input)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<VicariateSaveStatus> DeleteVicariateAsync(int id)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured parishes.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured parishes.</returns>
        public Task<List<VicariateParishOptionResult>> GetVicariateParishOptionsAsync(int id)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ParishOptions);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<VicariateSaveStatus> AddParishesToVicariateAsync(VicariateParishDTO input)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }
    }

    /// <summary>
    /// The user contexts the service tests use.
    /// </summary>
    public static class TestUsers
    {
        /// <summary>A signed-in user of diocese 1 with role 1.</summary>
        /// <returns>The user context.</returns>
        public static UserContextData SignedIn()
        {
            return new UserContextData { UserId = 7, DioceseId = 1, RoleId = 1 };
        }

        /// <summary>A request without a user.</summary>
        /// <returns>An empty user context.</returns>
        public static UserContextData Anonymous()
        {
            return new UserContextData();
        }
    }
}
