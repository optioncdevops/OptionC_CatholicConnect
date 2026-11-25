namespace CatholicConnect.Diocese.API.Tests.Security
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
        /// <returns>An empty look-up.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync(int userId, int roleId)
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
        /// <param name="entityId">The id.</param>
        /// <returns>0.</returns>
        public Task<int> FindLaunchUserIdAsync(string email, int entityId)
        {
            return Task.FromResult(0);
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
