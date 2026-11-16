namespace CatholicConnect.Diocese.Application.Contracts.Dashboard
{
    /// <summary>
    /// Service contract for the Dashboard page of the Diocese microservice.
    /// Service Responsibility:
    /// - Declares the dashboard read that returns ResultArgs; everything is of the signed-in user's diocese, and the personal data is decided by the user's role.
    /// </summary>
    public interface IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Dashboard page: the counts, the birthdays, the jubilees, the Bishop's message and the latest announcements.
        /// Request Flow: DashboardController.GetDashboard() -> IDashboardService.GetDashboardAsync().
        /// Validation Details: None.
        /// Business Logic: The latest announcements are the ones the announcement list shows the user (the one visibility rule), without the ones that have not started yet.
        /// Response Details: Success with a DashboardResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the dashboard.</returns>
        Task<ResultArgs> GetDashboardAsync();

        #endregion GET Methods
    }
}
