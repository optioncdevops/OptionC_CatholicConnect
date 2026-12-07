namespace CatholicConnect.Event.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ITokenRevocationRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_RevokedToken_Manage through IDapperHandler; the token id is the only input, there is no user scope to apply.
    /// </summary>
    public class TokenRevocationRepository(IDapperHandler dapperHandler): ITokenRevocationRepository
    {
        #region GET Methods

        /// <summary>
        /// Asks whether a token was signed out.
        /// </summary>
        /// <remarks>
        /// Purpose: The check run on every authenticated request, so a token that was signed out is refused.
        /// Request Flow: TokenRevocationEvents.OnTokenValidatedAsync() -> ITokenRevocationRepository.IsRevokedAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: A primary-key look-up of the token id on Event.RevokedToken.
        /// Repository Interaction: Runs StoredProcedure.RevokedTokenManage with ActionId 2 through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: True when the token id is on the deny list.
        /// </remarks>
        /// <param name="tokenId">The jti claim of the token.</param>
        /// <returns>True when the token id is on the deny list.</returns>
        public async Task<bool> IsRevokedAsync(string tokenId)
        {
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.RevokedTokenManage, RevocationParameters(DefaultNumber.Two, tokenId, null), CommandType.StoredProcedure) == (int)DefaultNumber.One;
        }

        /// <summary>
        /// Reads the time from which the tokens of a staff user are valid.
        /// </summary>
        /// <remarks>
        /// Purpose: The check run on every staff request, so a token issued before a password change is refused (QA D71).
        /// Request Flow: TokenRevocationEvents.OnTokenValidatedAsync() -> ITokenRevocationRepository.GetCutoffAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: A primary-key look-up of the user on Event.TokenCutoff.
        /// Repository Interaction: Runs StoredProcedure.TokenCutoffManage with ActionId 2 through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The cut-off, or null when the user has none.
        /// </remarks>
        /// <param name="userId">The user.</param>
        /// <returns>The cut-off (UTC), or null.</returns>
        public async Task<DateTime?> GetCutoffAsync(int userId)
        {
            return await dapperHandler.ExecuteScalarAsync<DateTime?>(StoredProcedure.TokenCutoffManage, CutoffParameters(DefaultNumber.Two, userId, null), CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Puts a token on the deny list until it would have expired anyway.
        /// </summary>
        /// <remarks>
        /// Purpose: The server side of Sign Out (QA D68).
        /// Request Flow: SignOutService.SignOutAsync() -> ITokenRevocationRepository.RevokeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure stores the token id once and deletes the rows of tokens that have expired.
        /// Repository Interaction: Runs StoredProcedure.RevokedTokenManage with ActionId 1 through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when the token is on the list.
        /// </remarks>
        /// <param name="tokenId">The jti claim of the token.</param>
        /// <param name="expiresAtUtc">When the token would have expired (UTC).</param>
        /// <returns>The procedure's result.</returns>
        public async Task<int> RevokeAsync(string tokenId, DateTime expiresAtUtc)
        {
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.RevokedTokenManage, RevocationParameters(DefaultNumber.One, tokenId, expiresAtUtc), CommandType.StoredProcedure);
        }

        #endregion POST Methods

        /// <summary>
        /// Builds the parameters of Event.usp_TokenCutoff_Manage.
        /// </summary>
        /// <param name="action">The ActionId of the procedure.</param>
        /// <param name="userId">The user.</param>
        /// <param name="validFromUtc">The cut-off (UTC), null for the read.</param>
        /// <returns>The parameters.</returns>
        private static DynamicParameters CutoffParameters(DefaultNumber action, int userId, DateTime? validFromUtc)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Authentication.ValidFromUtc, validFromUtc, DbType.DateTime2);
            return parameters;
        }

        /// <summary>
        /// Builds the parameters of Event.usp_RevokedToken_Manage.
        /// </summary>
        /// <param name="action">The ActionId of the procedure.</param>
        /// <param name="tokenId">The jti claim of the token.</param>
        /// <param name="expiresAtUtc">The expiry time (UTC), null for the check.</param>
        /// <returns>The parameters.</returns>
        private static DynamicParameters RevocationParameters(DefaultNumber action, string tokenId, DateTime? expiresAtUtc)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Authentication.Jti, tokenId, DbType.String, size: AuthenticationLimits.TokenIdMaxLength);
            parameters.Add(Params.Authentication.ExpiresAtUtc, expiresAtUtc, DbType.DateTime2);
            return parameters;
        }
    }
}
