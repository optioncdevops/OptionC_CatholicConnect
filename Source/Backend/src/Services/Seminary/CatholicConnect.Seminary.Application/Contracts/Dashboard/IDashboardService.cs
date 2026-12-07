namespace CatholicConnect.Seminary.Application.Contracts.Dashboard
{
    /// <summary>
    /// Business logic of the Dashboard (module 1): the figures, charts, staff, tasks and recent activity of the entered seminary. Read only.
    /// </summary>
    public interface IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Dashboard of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard page.
        /// Request Flow: DashboardController.GetDashboard() -> IDashboardService.GetDashboardAsync() -> IDashboardRepository.GetDashboardAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IDashboardRepository.GetDashboardAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a DashboardResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the Dashboard.</returns>
        Task<ResultArgs> GetDashboardAsync();

        #endregion GET Methods
    }
}
