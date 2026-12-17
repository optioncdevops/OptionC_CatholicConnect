namespace CatholicConnect.Parish.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ITokenRevocationRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_RevokedToken_Manage through IDapperHandler; only the token id and its expiry are stored, never the token.
    /// </summary>
    public class TokenRevocationRepository(IDapperHandler dapperHandler): ITokenRevocationRepository
    {
        #region GET Methods

        /// <summary>
        /// Asks whether a token was signed out.
        /// </summary>
        /// <remarks>
        /// Purpose: Refuse a copy of a token after its user signed out.
        /// Request Flow: JwtBearerEvents.OnTokenValidated -> ITokenRevocationRepository.IsRevokedAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure answers 1 when the id is on the list and 0 when it is not.
        /// Repository Interaction: Runs StoredProcedure.RevokedTokenManage (ActionId Two) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: True when the token is on the list.
        /// </remarks>
        /// <param name="tokenId">The jti claim of the token.</param>
        /// <returns>True when the token was signed out.</returns>
        public async Task<bool> IsRevokedAsync(string tokenId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Authentication.Jti, tokenId, DbType.String, size: AuthenticationLimits.TokenIdMaxLength);
            int revoked = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.RevokedTokenManage, parameters, CommandType.StoredProcedure);
            return revoked == (int)DefaultNumber.One;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Puts a token on the deny list until it would have expired.
        /// </summary>
        /// <remarks>
        /// Purpose: The server side of Sign Out.
        /// Request Flow: ISignOutService.SignOutAsync() -> ITokenRevocationRepository.RevokeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure stores the id once and removes the ids whose token has expired.
        /// Repository Interaction: Runs StoredProcedure.RevokedTokenManage (ActionId One) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number the procedure answers.
        /// </remarks>
        /// <param name="tokenId">The jti claim of the token.</param>
        /// <param name="expiresAtUtc">The expiry time of the token (UTC).</param>
        /// <returns>The number the procedure answers.</returns>
        public async Task<int> RevokeAsync(string tokenId, DateTime expiresAtUtc)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Authentication.Jti, tokenId, DbType.String, size: AuthenticationLimits.TokenIdMaxLength);
            parameters.Add(Params.Authentication.ExpiresAtUtc, expiresAtUtc, DbType.DateTime2);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.RevokedTokenManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        #endregion POST Methods
    }
}
