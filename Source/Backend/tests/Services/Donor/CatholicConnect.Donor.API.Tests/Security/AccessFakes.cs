namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Hand-written fake of IAuthenticationRepository for the security tests: answers one configured database access check and nothing else.
    /// </summary>
    /// <param name="hasAccess">What Donor.usp_Authentication_GetAccess would answer.</param>
    public sealed class FakeAccessRepository(bool hasAccess): IAuthenticationRepository
    {
        /// <summary>Not used by the security tests.</summary>
        /// <param name="email">Ignored.</param>
        /// <param name="password">Ignored.</param>
        /// <returns>An empty look-up.</returns>
        public Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password)
        {
            return Task.FromResult(new AccountLookupResult());
        }

        /// <summary>Not used by the security tests.</summary>
        /// <param name="userId">Ignored.</param>
        /// <param name="organizationId">Ignored.</param>
        /// <param name="roleId">Ignored.</param>
        /// <returns>An empty look-up.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync(int userId, int organizationId, int roleId)
        {
            return Task.FromResult(new AccountLookupResult());
        }

        /// <summary>Returns the configured access.</summary>
        /// <returns>The configured access.</returns>
        public Task<bool> HasAccessAsync()
        {
            return Task.FromResult(hasAccess);
        }

        /// <summary>Not used by the security tests.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>0.</returns>
        public Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            return Task.FromResult(0);
        }
    }

    /// <summary>
    /// Hand-written fake of IJwtTokenGenerator for the security tests: a fixed token.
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
