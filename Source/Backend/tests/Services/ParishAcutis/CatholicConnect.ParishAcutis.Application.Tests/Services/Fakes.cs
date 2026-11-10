namespace CatholicConnect.ParishAcutis.Application.Tests.Services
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

        /// <summary>Gets the number of GetAccountByIdAsync calls.</summary>
        public int AccountByIdCalls { get; private set; }

        /// <summary>Gets the feature asked for by the last GetAccessRightAsync call.</summary>
        public int RequestedFeatureId { get; private set; }

        /// <summary>Gets the hash stored by the last ChangePasswordAsync call.</summary>
        public string? StoredHash { get; private set; }

        /// <summary>Returns the configured look-up.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>The configured look-up.</returns>
        public Task<AccountLookupResult> GetAccountByEmailAsync(string email)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Lookup);
        }

        /// <summary>Counts the call and returns the configured look-up.</summary>
        /// <returns>The configured look-up.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync()
        {
            AccountByIdCalls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Lookup);
        }

        /// <summary>Records the feature and returns the configured access right.</summary>
        /// <param name="featureId">The feature asked for.</param>
        /// <returns>The configured access right.</returns>
        public Task<int> GetAccessRightAsync(int featureId)
        {
            RequestedFeatureId = featureId;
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
    /// The user contexts the service tests use.
    /// </summary>
    public static class TestUsers
    {
        /// <summary>A signed-in user with role 1.</summary>
        /// <returns>The user context.</returns>
        public static UserContextData SignedIn()
        {
            return new UserContextData { UserId = 7, RoleId = 1 };
        }

        /// <summary>A request without a user.</summary>
        /// <returns>An empty user context.</returns>
        public static UserContextData Anonymous()
        {
            return new UserContextData();
        }
    }
}
