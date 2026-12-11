namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IRosaryRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Rosary_Get through IDapperHandler; only Result DTOs leave this layer.
    /// </summary>
    public class RosaryRepository(IDapperHandler dapperHandler): IRosaryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the mysteries and the prayers of the Rosary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Rosary tab of the Prayer page.
        /// Request Flow: IRosaryService.GetRosaryAsync() -> IRosaryRepository.GetRosaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure returns the church-wide texts, so nothing is scoped to the parish or the user.
        /// Repository Interaction: Runs StoredProcedure.RosaryGet through IDapperHandler.QueryMultipleAsync (the mysteries, then the prayers).
        /// Response Details: A RosaryResult.
        /// </remarks>
        /// <returns>The twenty mysteries and the prayers.</returns>
        public async Task<RosaryResult> GetRosaryAsync()
        {
            var rosary = await dapperHandler.QueryMultipleAsync(StoredProcedure.RosaryGet, new DynamicParameters(), async grid => new RosaryResult
            {
                Mysteries = [.. await grid.ReadAsync<RosaryMysteryResult>()],
                Prayers = [.. await grid.ReadAsync<RosaryPrayerResult>()]
            }, CommandType.StoredProcedure);
            return rosary;
        }

        #endregion GET Methods
    }
}
