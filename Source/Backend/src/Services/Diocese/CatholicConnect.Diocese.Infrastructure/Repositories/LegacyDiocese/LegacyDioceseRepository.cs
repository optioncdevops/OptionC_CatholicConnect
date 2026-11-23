namespace CatholicConnect.Diocese.Infrastructure.Repositories.LegacyDiocese
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILegacyDioceseRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Reads the legacy link of UserContextData.DioceseId and UserContextData.UserId through IDapperHandler; only Result DTOs leave this layer.
    /// </summary>
    public class LegacyDioceseRepository(IDapperHandler dapperHandler, UserContextData userContext): ILegacyDioceseRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the legacy link of the signed-in account: its diocese's legacy diocese and its own legacy login.
        /// </summary>
        /// <remarks>
        /// Purpose: Tell the guard of the legacy forwarder as which legacy diocese and user a call is made.
        /// Request Flow: ILegacyDioceseService.GetForwardAccessAsync() -> ILegacyDioceseRepository.GetLegacyLinkAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId (from the token); the procedure answers only a live, not closed, linked
        /// diocese, with the account's own login (or none) and whether that login must be created or brought up to date.
        /// Repository Interaction: Runs StoredProcedure.LegacyLinkGet (seeks on PK_Diocese, PK_LegacyDioceseXref, PK_UserDetails, PK_LegacyUserXref and
        /// IX_LegacyUserXref_LegacyDioceseId) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The link, or null.
        /// </remarks>
        /// <returns>The link or null.</returns>
        public async Task<LegacyDioceseLinkResult?> GetLegacyLinkAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var link = await dapperHandler.QueryFirstOrDefaultAsync<LegacyDioceseLinkResult>(StoredProcedure.LegacyLinkGet, parameters, CommandType.StoredProcedure);
            return link;
        }

        #endregion GET Methods
    }
}
