namespace CatholicConnect.Diocese.Infrastructure.Repositories.Dashboard
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDashboardRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Dashboard_Get through IDapperHandler, limited to UserContextData.DioceseId and decided for UserContextData.RoleId; only Result DTOs leave this layer.
    /// </summary>
    public class DashboardRepository(IDapperHandler dapperHandler, UserContextData userContext): IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the dashboard of the signed-in user's diocese: the counts, the personal-data flag, the birthdays, the jubilees, the Bishop's message and the text of the named announcements.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Dashboard page.
        /// Request Flow: IDashboardService.GetDashboardAsync() -> IDashboardRepository.GetDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese and the role of the token and the ids of the announcements the service chose as a JSON array; the procedure empties the birthdays and the jubilees
        /// when the role has no right on a people page.
        /// Repository Interaction: Runs StoredProcedure.DashboardGet through IDapperHandler.QueryMultipleAsync (counts, personal-data flag, birthdays, jubilees, Bishop's message, announcement texts).
        /// Response Details: The dashboard; Announcements holds only the identifier and the text of each announcement.
        /// </remarks>
        /// <param name="announcementIds">The ids of the announcements to read the text of.</param>
        /// <returns>The dashboard.</returns>
        public async Task<DashboardResult> GetDashboardAsync(List<int> announcementIds)
        {
            ArgumentNullException.ThrowIfNull(announcementIds);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Dashboard.AnnouncementIds, CommonMethods.SerializeObject(announcementIds), DbType.String);
            var dashboard = await dapperHandler.QueryMultipleAsync(StoredProcedure.DashboardGet, parameters, async grid => new DashboardResult
            {
                Counts = await grid.ReadSingleAsync<DashboardCountsResult>(),
                CanSeePeople = await grid.ReadSingleAsync<bool>(),
                Birthdays = [.. await grid.ReadAsync<DashboardBirthdayResult>()],
                Jubilees = [.. await grid.ReadAsync<DashboardJubileeResult>()],
                BishopMessage = await grid.ReadFirstOrDefaultAsync<DashboardBishopMessageResult>(),
                Announcements = [.. await grid.ReadAsync<DashboardAnnouncementResult>()]
            }, CommandType.StoredProcedure);
            return dashboard;
        }

        #endregion GET Methods
    }
}
