namespace CatholicConnect.Congregation.Infrastructure.Repositories.Dashboard
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDashboardRepository for the Congregation microservice.
    /// Infrastructure Responsibility:
    /// - Calls Congregation.usp_Portal_Manage through IDapperHandler with the scope of the token (UserContextData: congregation, province, house); only Result DTOs leave this layer.
    /// </summary>
    public class DashboardRepository(IDapperHandler dapperHandler, UserContextData userContext): IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the dashboard counts in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard of the Congregation portal.
        /// Request Flow: DashboardService.GetDashboardAsync() -> DashboardRepository.GetDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The scope is the token's congregation, province (0 = none) and house (0 = none, a Provincial).
        /// Repository Interaction: Runs StoredProcedure.PortalManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The counts (zeros when nothing is in scope).
        /// </remarks>
        /// <returns>The counts.</returns>
        public async Task<DashboardResult> GetDashboardAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.HouseId, userContext.HouseId > 0 ? userContext.HouseId : null, DbType.Int32);
            var dashboard = await dapperHandler.QueryFirstOrDefaultAsync<DashboardResult>(StoredProcedure.PortalManage, parameters, CommandType.StoredProcedure);
            return dashboard ?? new DashboardResult();
        }

        #endregion GET Methods
    }
}
