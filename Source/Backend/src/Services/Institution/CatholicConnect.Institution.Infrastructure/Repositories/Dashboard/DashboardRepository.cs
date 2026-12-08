namespace CatholicConnect.Institution.Infrastructure.Repositories.Dashboard
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDashboardRepository for the Institution microservice (Institutions phase IN3, item IN3-7).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_Dashboard_Get (script 830) through IDapperHandler for the institution of UserContextData.
    /// </summary>
    public class DashboardRepository(IDapperHandler dapperHandler, UserContextData userContext): IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the counts of the token's institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard cards.
        /// Request Flow: DashboardService.GetDashboardAsync() -> DashboardRepository.GetDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: One row of counts; the institution is UserContextData.InstitutionId.
        /// Repository Interaction: Runs StoredProcedure.DashboardGet through IDapperHandler.QuerySingleAsync (no ActionId: one purpose).
        /// Response Details: The counts.
        /// </remarks>
        /// <returns>The counts.</returns>
        public async Task<DashboardResult> GetDashboardAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<DashboardResult>(StoredProcedure.DashboardGet, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods
    }
}
