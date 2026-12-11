namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILivestreamRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Livestream_Get through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class LivestreamRepository(IDapperHandler dapperHandler, UserContextData userContext): ILivestreamRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Livestream tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The Livestream and videos tab of the Prayer page.
        /// Request Flow: ILivestreamService.GetLivestreamAsync() -> ILivestreamRepository.GetLivestreamAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure picks the featured broadcast, the upcoming ones, the latest homilies and the formation videos with the caller's progress.
        /// Repository Interaction: Runs StoredProcedure.LivestreamGet through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A LivestreamResult.
        /// </remarks>
        /// <returns>The featured broadcast, the upcoming ones, the homilies and the formation videos.</returns>
        public async Task<LivestreamResult> GetLivestreamAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var livestream = await dapperHandler.QueryMultipleAsync(StoredProcedure.LivestreamGet, parameters, async grid => new LivestreamResult
            {
                Featured = (await grid.ReadAsync<LivestreamEventResult>()).FirstOrDefault(),
                Upcoming = [.. await grid.ReadAsync<UpcomingEventResult>()],
                Homilies = [.. await grid.ReadAsync<HomilyResult>()],
                Videos = [.. await grid.ReadAsync<FormationVideoResult>()]
            }, CommandType.StoredProcedure);
            return livestream;
        }

        #endregion GET Methods
    }
}
