namespace CatholicConnect.ParishAcutis.Application.Tests.Services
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

        /// <summary>Gets the number of GetAccountByIdAsync calls.</summary>
        public int AccountByIdCalls { get; private set; }

        /// <summary>Gets the feature asked for by the last GetAccessRightAsync call.</summary>
        public int RequestedFeatureId { get; private set; }

        /// <summary>Gets the password passed to the last GetAccountByEmailAsync call.</summary>
        public string? SignInPassword { get; private set; }

        /// <summary>Gets the input of the last ChangePasswordAsync call.</summary>
        public ChangePasswordDTO? PasswordChange { get; private set; }

        /// <summary>Gets or sets a value indicating whether RecordLoginAsync throws (the other calls still answer).</summary>
        public bool RecordLoginThrows { get; set; }

        /// <summary>Gets the sign-ins recorded through RecordLoginAsync: the user and the client information of each call.</summary>
        public List<(int UserId, SignInClientDTO? Client)> RecordedLogins { get; } = [];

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

        /// <summary>Counts the call and returns the configured look-up.</summary>
        /// <returns>The configured look-up.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync()
        {
            AccountByIdCalls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Lookup);
        }

        /// <summary>Gets or sets the profile answered by GetProfileAsync.</summary>
        public UserProfileResult? Profile { get; set; }

        /// <summary>Gets the number of GetProfileAsync calls.</summary>
        public int ProfileCalls { get; private set; }

        /// <summary>Counts the call and returns the configured profile.</summary>
        /// <returns>The configured profile.</returns>
        public Task<UserProfileResult?> GetProfileAsync()
        {
            ProfileCalls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Profile);
        }

        /// <summary>Records the feature and returns the configured access right.</summary>
        /// <param name="featureId">The feature asked for.</param>
        /// <returns>The configured access right.</returns>
        public Task<int> GetAccessRightAsync(int featureId)
        {
            RequestedFeatureId = featureId;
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

        /// <summary>Records the sign-in, or throws when RecordLoginThrows is set.</summary>
        /// <param name="userId">The user who signed in.</param>
        /// <param name="client">The client address and browser.</param>
        /// <returns>1.</returns>
        public Task<int> RecordLoginAsync(int userId, SignInClientDTO? client)
        {
            if (RecordLoginThrows)
            {
                throw new InvalidOperationException("test");
            }

            RecordedLogins.Add((userId, client));
            return Task.FromResult(1);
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
