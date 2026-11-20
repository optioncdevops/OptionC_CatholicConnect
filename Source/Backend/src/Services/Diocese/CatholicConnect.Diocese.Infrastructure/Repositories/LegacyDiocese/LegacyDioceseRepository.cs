namespace CatholicConnect.Diocese.Infrastructure.Repositories.LegacyDiocese
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILegacyDioceseRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Reads the legacy link of UserContextData.DioceseId through IDapperHandler; only Result DTOs leave this layer.
    /// </summary>
    public class LegacyDioceseRepository(IDapperHandler dapperHandler, UserContextData userContext): ILegacyDioceseRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the legacy link of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Tell the guard of the legacy forwarder as which legacy diocese and user a call is made.
        /// Request Flow: ILegacyDioceseService.GetForwardAccessAsync() -> ILegacyDioceseRepository.GetLegacyLinkAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId (from the token); the procedure answers only a live, not closed diocese with both ids set.
        /// Repository Interaction: Runs StoredProcedure.LegacyLinkGet (a seek on PK_Diocese) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The link, or null.
        /// </remarks>
        /// <returns>The link or null.</returns>
        public async Task<LegacyDioceseLinkResult?> GetLegacyLinkAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var link = await dapperHandler.QueryFirstOrDefaultAsync<LegacyDioceseLinkResult>(StoredProcedure.LegacyLinkGet, parameters, CommandType.StoredProcedure);
            return link;
        }

        #endregion GET Methods
    }
}
