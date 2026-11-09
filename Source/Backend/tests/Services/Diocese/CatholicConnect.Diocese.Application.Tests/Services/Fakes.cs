namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IAuthenticationRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeAuthenticationRepository: IAuthenticationRepository
    {
        /// <summary>Gets or sets the answer of the look-ups.</summary>
        public AccountLookupResult Lookup { get; set; } = new();

        /// <summary>Gets or sets the access right answered by GetAccessRightAsync.</summary>
        public int AccessRight { get; set; }

        /// <summary>Gets or sets the rows answered by ChangePasswordAsync.</summary>
        public int ChangedRows { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the role asked for by the last GetAccountByIdAsync call.</summary>
        public int RequestedRoleId { get; private set; }

        /// <summary>Gets the hash stored by the last ChangePasswordAsync call.</summary>
        public string? StoredHash { get; private set; }

        /// <summary>Returns the configured look-up.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>The configured look-up.</returns>
        public Task<AccountLookupResult> GetAccountByEmailAsync(string email)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Lookup);
        }

        /// <summary>Records the role and returns the configured look-up.</summary>
        /// <param name="userId">Ignored.</param>
        /// <param name="roleId">The role asked for.</param>
        /// <returns>The configured look-up.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync(int userId, int roleId)
        {
            RequestedRoleId = roleId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Lookup);
        }

        /// <summary>Returns the configured access right.</summary>
        /// <param name="featureId">Ignored.</param>
        /// <returns>The configured access right.</returns>
        public Task<int> GetAccessRightAsync(int featureId)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AccessRight);
        }

        /// <summary>Records the hash and returns the configured rows.</summary>
        /// <param name="passwordHash">The new hash.</param>
        /// <returns>The configured rows.</returns>
        public Task<int> ChangePasswordAsync(string passwordHash)
        {
            StoredHash = passwordHash;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ChangedRows);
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
        /// <param name="input">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<DioceseUpdateStatus> UpdateDioceseAsync(DioceseDTO input)
        {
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

        /// <summary>Gets or sets the status answered by UpdateVicariateAsync and DeleteVicariateAsync.</summary>
        public VicariateSaveStatus Status { get; set; } = VicariateSaveStatus.Done;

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
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new VicariateOptionsResult());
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
