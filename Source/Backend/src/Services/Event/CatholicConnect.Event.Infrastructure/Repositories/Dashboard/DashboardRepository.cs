namespace CatholicConnect.Event.Infrastructure.Repositories.Dashboard
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDashboardRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Dashboard_Get through IDapperHandler; the parish comes from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class DashboardRepository(IDapperHandler dapperHandler, UserContextData userContext): IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the figures of the dashboard of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard page.
        /// Request Flow: IDashboardService.GetDashboardAsync() -> DashboardRepository.GetDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the summary row, the revenue rows and the next events from the three result sets of one procedure call; a missing summary row gives an empty result.
        /// Repository Interaction: Runs StoredProcedure.DashboardGet (one action, no ActionId) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DashboardResult.
        /// </remarks>
        /// <returns>The dashboard figures.</returns>
        public async Task<DashboardResult> GetDashboardAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var dashboard = await dapperHandler.QueryMultipleAsync(StoredProcedure.DashboardGet, parameters, async grid =>
            {
                var summary = await grid.ReadFirstOrDefaultAsync<DashboardResult>() ?? new DashboardResult();
                summary.Revenue = [.. await grid.ReadAsync<DashboardRevenueResult>()];
                summary.NextEvents = [.. await grid.ReadAsync<DashboardEventResult>()];
                return summary;
            }, CommandType.StoredProcedure);
            return dashboard;
        }

        #endregion GET Methods
    }
}
