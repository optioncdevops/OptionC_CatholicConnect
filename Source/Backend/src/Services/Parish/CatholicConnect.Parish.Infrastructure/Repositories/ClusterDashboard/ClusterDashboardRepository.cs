namespace CatholicConnect.Parish.Infrastructure.Repositories.ClusterDashboard
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IClusterDashboardRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_ClusterDashboard_Get through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ClusterDashboardRepository(IDapperHandler dapperHandler, UserContextData userContext): IClusterDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Cluster Dashboard of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Cluster Dashboard page.
        /// Request Flow: IClusterDashboardService.GetClusterDashboardAsync() -> IClusterDashboardRepository.GetAsync() -> SQL Server.
        /// Validation Details: ClusterDashboardQueryDTOValidator ran before the action, so both dates are present.
        /// Business Logic: Passes the token's parish and user, the filter and the period; the six result sets are read in one round trip, to their end.
        /// Repository Interaction: Runs StoredProcedure.ClusterDashboardGet through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The dashboard; Cluster is null and the lists empty when the parish is in no live cluster.
        /// </remarks>
        /// <param name="query">The parish filter and the period.</param>
        /// <returns>The dashboard.</returns>
        public async Task<ClusterDashboardResult> GetAsync(ClusterDashboardQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.ClusterDashboard.FilterParishId, query.FilterParishId, DbType.Int32);
            parameters.Add(Params.ClusterDashboard.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.ClusterDashboard.DateTo, query.DateTo, DbType.Date);
            var dashboard = await dapperHandler.QueryMultipleAsync(StoredProcedure.ClusterDashboardGet, parameters, async grid => new ClusterDashboardResult
            {
                Cluster = await grid.ReadFirstOrDefaultAsync<ClusterDashboardClusterResult>(),
                Parishes = [.. await grid.ReadAsync<ClusterDashboardParishResult>()],
                Figures = [.. await grid.ReadAsync<ClusterDashboardFigureResult>()],
                Totals = await grid.ReadFirstOrDefaultAsync<ClusterDashboardFigureBaseResult>() ?? new ClusterDashboardFigureBaseResult(),
                Events = [.. await grid.ReadAsync<ClusterDashboardEventResult>()],
                Approvals = [.. await grid.ReadAsync<ClusterDashboardApprovalResult>()]
            }, CommandType.StoredProcedure);
            return dashboard;
        }

        #endregion GET Methods
    }
}
