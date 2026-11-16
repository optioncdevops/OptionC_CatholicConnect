namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Dashboard
{
    /// <summary>
    /// Repository interface for the Dashboard page of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_Dashboard_Get call used by DashboardService; the diocese and the role come from UserContextData, never from a request.
    /// </summary>
    public interface IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the dashboard of the signed-in user's diocese: the counts, the personal-data flag, the birthdays, the jubilees, the Bishop's message and the text of the named announcements.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Dashboard page.
        /// Request Flow: IDashboardService.GetDashboardAsync() -> IDashboardRepository.GetDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese and the role of the token and the ids of the announcements the service chose (by the visibility rule of the announcement list); the birthdays and the
        /// jubilees are empty when the role has no right on a people page.
        /// Repository Interaction: Runs StoredProcedure.DashboardGet through IDapperHandler.QueryMultipleAsync (six result sets).
        /// Response Details: The dashboard; Announcements holds only the identifier and the text of each announcement.
        /// </remarks>
        /// <param name="announcementIds">The ids of the announcements to read the text of.</param>
        /// <returns>The dashboard.</returns>
        Task<DashboardResult> GetDashboardAsync(List<int> announcementIds);

        #endregion GET Methods
    }
}
