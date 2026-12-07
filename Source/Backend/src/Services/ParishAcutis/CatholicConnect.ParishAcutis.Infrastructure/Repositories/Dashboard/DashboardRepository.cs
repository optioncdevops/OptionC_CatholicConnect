namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.Dashboard
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDashboardRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls ParishAcutis.usp_Dashboard_Manage through IDapperHandler; only Result DTOs leave this layer.
    /// </summary>
    public class DashboardRepository(IDapperHandler dapperHandler): IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the dashboard counts of the dioceses and the parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the dashboard cards.
        /// Request Flow: IDashboardService.GetDashboardSummaryAsync() -> IDashboardRepository.GetDashboardSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Set-based counts in one round trip; records that are deleted are not counted.
        /// Repository Interaction: Runs StoredProcedure.DashboardManage with ActionId DefaultNumber.One (summary) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The counts of the dioceses (first result set) and of the parishes (second result set).
        /// </remarks>
        /// <returns>The dashboard counts.</returns>
        public async Task<DashboardSummaryResult> GetDashboardSummaryAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            var summary = await dapperHandler.QueryMultipleAsync(StoredProcedure.DashboardManage, parameters, async grid => new DashboardSummaryResult
            {
                Dioceses = await grid.ReadSingleAsync<DashboardCountResult>(),
                Parishes = await grid.ReadSingleAsync<DashboardCountResult>()
            }, CommandType.StoredProcedure);
            return summary;
        }

        #endregion GET Methods
    }
}
