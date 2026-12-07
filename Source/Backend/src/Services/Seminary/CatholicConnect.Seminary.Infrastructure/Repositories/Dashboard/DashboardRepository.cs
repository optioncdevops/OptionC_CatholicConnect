namespace CatholicConnect.Seminary.Infrastructure.Repositories.Dashboard
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDashboardRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_Dashboard_Manage through IDapperHandler with the seminary and the caller of the token (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class DashboardRepository(IDapperHandler dapperHandler, UserContextData userContext): IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Dashboard of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard page.
        /// Request Flow: DashboardService.GetDashboardAsync() -> DashboardRepository.GetDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The caller and the seminary come from the token; the window and list sizes are DashboardLimits.
        /// Repository Interaction: Runs StoredProcedure.DashboardManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (seven result sets).
        /// Response Details: The Dashboard.
        /// </remarks>
        /// <returns>The Dashboard.</returns>
        public async Task<DashboardResult> GetDashboardAsync()
        {
            try
            {
                var parameters = new DynamicParameters();
                parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
                parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
                parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
                parameters.Add(Params.Dashboard.WindowDays, DashboardLimits.WindowDays, DbType.Int32);
                parameters.Add(Params.Dashboard.ListSize, DashboardLimits.TaskListSize, DbType.Int32);
                parameters.Add(Params.Dashboard.TopRows, DashboardLimits.TopRows, DbType.Int32);
                return await dapperHandler.QueryMultipleAsync(StoredProcedure.DashboardManage, parameters, async grid => new DashboardResult
                {
                    Figures = await grid.ReadSingleAsync<DashboardFiguresResult>(),
                    Stages = [.. await grid.ReadAsync<DashboardStageResult>()],
                    Admissions = [.. await grid.ReadAsync<DashboardAdmissionMonthResult>()],
                    Staff = [.. await grid.ReadAsync<DashboardStaffResult>()],
                    TaskCounts = [.. await grid.ReadAsync<DashboardTaskCountResult>()],
                    Tasks = [.. await grid.ReadAsync<DashboardTaskResult>()],
                    Activity = [.. await grid.ReadAsync<DashboardActivityResult>()],
                }, CommandType.StoredProcedure);
            }
            catch (Exception)
            {
                throw;
            }
        }

        #endregion GET Methods
    }
}
