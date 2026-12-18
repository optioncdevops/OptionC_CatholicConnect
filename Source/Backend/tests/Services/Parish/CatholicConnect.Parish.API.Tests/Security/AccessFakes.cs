namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// Hand-written fake of IAuthenticationRepository for the access tests: answers one configured access right and nothing else.
    /// </summary>
    /// <param name="accessRight">The access right every check answers.</param>
    public sealed class FakeAccessRepository(int accessRight): IAuthenticationRepository
    {
        /// <summary>Not used by the access tests.</summary>
        /// <param name="email">Ignored.</param>
        /// <param name="password">Ignored.</param>
        /// <returns>An empty look-up.</returns>
        public Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password)
        {
            return Task.FromResult(new AccountLookupResult());
        }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="userId">Ignored.</param>
        /// <param name="roleId">Ignored.</param>
        /// <param name="parishId">Ignored.</param>
        /// <returns>An empty look-up.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync(int userId, int roleId, int parishId)
        {
            return Task.FromResult(new AccountLookupResult());
        }

        /// <summary>Returns the configured access right.</summary>
        /// <param name="featureId">Ignored.</param>
        /// <returns>The configured access right.</returns>
        public Task<int> GetAccessRightAsync(int featureId)
        {
            return Task.FromResult(accessRight);
        }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>0.</returns>
        public Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            return Task.FromResult(0);
        }

        /// <summary>Answers 0: no transfer is ever consumed by this fake.</summary>
        /// <param name="transferId">The transfer id.</param>
        /// <returns>0.</returns>
        public Task<int> ConsumeLoginTransferAsync(Guid transferId)
        {
            return Task.FromResult(0);
        }

        /// <summary>Answers 0: no CFR launch account is ever found by this fake.</summary>
        /// <param name="email">The e-mail.</param>
        /// <returns>0.</returns>
        public Task<int> FindLaunchUserIdAsync(string email)
        {
            return Task.FromResult(0);
        }

        /// <summary>Answers that the attempt may go on.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>Zero.</returns>
        public Task<int> BeginSignInAttemptAsync(string email)
        {
            return Task.FromResult(0);
        }

        /// <summary>Answers that the address is not locked after a wrong password.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>Zero.</returns>
        public Task<int> GetSignInLockSecondsAsync(string email)
        {
            return Task.FromResult(0);
        }

        /// <summary>Does nothing.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>A completed task.</returns>
        public Task ClearSignInFailuresAsync(string email)
        {
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Hand-written fake of IAuthenticationRepository for the access tests of an action whose feature differs from its controller's: answers the configured right
    /// for one feature and Deny for every other, and records the feature checked.
    /// </summary>
    /// <param name="allowedFeatureId">The feature that has the right.</param>
    /// <param name="accessRight">The access right of that feature.</param>
    public sealed class FakeFeatureAccessRepository(int allowedFeatureId, int accessRight): IAuthenticationRepository
    {
        /// <summary>Gets the feature of the last check.</summary>
        public int? CheckedFeatureId { get; private set; }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="email">Ignored.</param>
        /// <param name="password">Ignored.</param>
        /// <returns>An empty look-up.</returns>
        public Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password)
        {
            return Task.FromResult(new AccountLookupResult());
        }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="userId">Ignored.</param>
        /// <param name="roleId">Ignored.</param>
        /// <param name="parishId">Ignored.</param>
        /// <returns>An empty look-up.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync(int userId, int roleId, int parishId)
        {
            return Task.FromResult(new AccountLookupResult());
        }

        /// <summary>Records the feature and returns the configured right for it, else Deny.</summary>
        /// <param name="featureId">The feature checked.</param>
        /// <returns>The access right.</returns>
        public Task<int> GetAccessRightAsync(int featureId)
        {
            CheckedFeatureId = featureId;
            return Task.FromResult(featureId == allowedFeatureId ? accessRight : (int)AccessRight.Deny);
        }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>0.</returns>
        public Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            return Task.FromResult(0);
        }

        /// <summary>Answers 0: no transfer is ever consumed by this fake.</summary>
        /// <param name="transferId">The transfer id.</param>
        /// <returns>0.</returns>
        public Task<int> ConsumeLoginTransferAsync(Guid transferId)
        {
            return Task.FromResult(0);
        }

        /// <summary>Answers 0: no CFR launch account is ever found by this fake.</summary>
        /// <param name="email">The e-mail.</param>
        /// <returns>0.</returns>
        public Task<int> FindLaunchUserIdAsync(string email)
        {
            return Task.FromResult(0);
        }

        /// <summary>Answers that the attempt may go on.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>Zero.</returns>
        public Task<int> BeginSignInAttemptAsync(string email)
        {
            return Task.FromResult(0);
        }

        /// <summary>Answers that the address is not locked after a wrong password.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>Zero.</returns>
        public Task<int> GetSignInLockSecondsAsync(string email)
        {
            return Task.FromResult(0);
        }

        /// <summary>Does nothing.</summary>
        /// <param name="email">Ignored.</param>
        /// <returns>A completed task.</returns>
        public Task ClearSignInFailuresAsync(string email)
        {
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Hand-written fake of IJwtTokenGenerator for the access tests: a fixed token.
    /// </summary>
    public sealed class FakeTokenGenerator: IJwtTokenGenerator
    {
        /// <summary>Returns a fixed token.</summary>
        /// <param name="account">Ignored.</param>
        /// <returns>The fixed token.</returns>
        public TokenResult CreateToken(AccountBaseResult account)
        {
            return new TokenResult { Token = "token", ExpiresAt = DateTime.UnixEpoch };
        }
    }
}
