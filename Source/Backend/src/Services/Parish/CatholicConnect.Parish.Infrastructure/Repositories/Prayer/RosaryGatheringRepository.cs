namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IRosaryGatheringRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls StoredProcedure.RosaryGatheringGet through IDapperHandler with the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class RosaryGatheringRepository(IDapperHandler dapperHandler, UserContextData userContext): IRosaryGatheringRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the rosary gatherings of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pray With The Parish card of the Rosary tab.
        /// Request Flow: IRosaryGatheringService.GetRosaryGatheringsAsync() -> IRosaryGatheringRepository.GetRosaryGatheringsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure returns the gatherings of the caller's parish that are not deleted, in their order; a parish has a handful, so the list is not paged.
        /// Repository Interaction: Runs StoredProcedure.RosaryGatheringGet through IDapperHandler.QueryAsync.
        /// Response Details: The gatherings.
        /// </remarks>
        /// <returns>The gatherings in their order.</returns>
        public async Task<List<RosaryGatheringResult>> GetRosaryGatheringsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<RosaryGatheringResult>(StoredProcedure.RosaryGatheringGet, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods
    }
}
