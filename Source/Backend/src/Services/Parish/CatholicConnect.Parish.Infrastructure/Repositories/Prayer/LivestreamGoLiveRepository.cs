namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILivestreamGoLiveRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls StoredProcedure.LivestreamEventGoLive through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class LivestreamGoLiveRepository(IDapperHandler dapperHandler, UserContextData userContext): ILivestreamGoLiveRepository
    {
        #region POST Methods

        /// <summary>
        /// Tells the members who asked for it that a livestream event of the caller's parish is live.
        /// </summary>
        /// <remarks>
        /// Purpose: The Go Live button of the livestream events list.
        /// Request Flow: ILivestreamGoLiveService.GoLiveLivestreamAsync() -> ILivestreamGoLiveRepository.GoLiveLivestreamAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: In one transaction the procedure writes a bell notice for every opted-in member and stamps the event, so a second call changes nothing.
        /// Repository Interaction: Runs StoredProcedure.LivestreamEventGoLive through IDapperHandler.QuerySingleAsync.
        /// Response Details: The number notified in Result, -1 when already announced, -2 when the event is not found.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> GoLiveLivestreamAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.LivestreamEventGoLive, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
