namespace CatholicConnect.Parish.Application.Tests.Services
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

        /// <summary>Gets the parish of the last account look-up.</summary>
        public int RequestedParishId { get; private set; }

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

        /// <summary>Records the user, the role and the parish and returns the configured look-up.</summary>
        /// <param name="userId">The account asked for.</param>
        /// <param name="roleId">The role asked for.</param>
        /// <param name="parishId">The parish asked for.</param>
        /// <returns>The configured look-up.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync(int userId, int roleId, int parishId)
        {
            RequestedRoleId = roleId;
            RequestedUserId = userId;
            RequestedParishId = parishId;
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

        /// <summary>Gets or sets the seconds BeginSignInAttemptAsync answers (0 = the attempt may go on).</summary>
        public int LockSeconds { get; set; }

        /// <summary>Gets or sets the seconds GetSignInLockSecondsAsync answers after a wrong password (0 = the address is not locked).</summary>
        public int LockSecondsAfterFailure { get; set; }

        /// <summary>Gets the calls of the sign-in limit with their e-mail address, in order ("attempt", "read" or "clear").</summary>
        public List<(string Call, string Email)> ThrottleCalls { get; } = [];

        /// <summary>Records the attempt and answers the configured seconds.</summary>
        /// <param name="email">The e-mail address.</param>
        /// <returns>The configured seconds.</returns>
        public Task<int> BeginSignInAttemptAsync(string email)
        {
            ThrottleCalls.Add(("attempt", email));
            return Task.FromResult(LockSeconds);
        }

        /// <summary>Records the read and answers the configured seconds.</summary>
        /// <param name="email">The e-mail address.</param>
        /// <returns>The configured seconds.</returns>
        public Task<int> GetSignInLockSecondsAsync(string email)
        {
            ThrottleCalls.Add(("read", email));
            return Task.FromResult(LockSecondsAfterFailure);
        }

        /// <summary>Records that the failures of the address were forgotten.</summary>
        /// <param name="email">The e-mail address.</param>
        /// <returns>A completed task.</returns>
        public Task ClearSignInFailuresAsync(string email)
        {
            ThrottleCalls.Add(("clear", email));
            return Task.CompletedTask;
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
        /// <summary>A signed-in user of parish 12 in diocese 1 with role 1.</summary>
        /// <returns>The user context.</returns>
        public static UserContextData SignedIn()
        {
            return new UserContextData { UserId = 7, DioceseId = 1, ParishId = 12, RoleId = 1 };
        }

        /// <summary>A request without a user.</summary>
        /// <returns>An empty user context.</returns>
        public static UserContextData Anonymous()
        {
            return new UserContextData();
        }
    }
}
