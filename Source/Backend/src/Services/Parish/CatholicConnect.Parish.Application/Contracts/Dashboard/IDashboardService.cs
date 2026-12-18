namespace CatholicConnect.Parish.Application.Contracts.Dashboard
{
    /// <summary>
    /// Business logic of the dashboard of the Parish microservice (menu "Dashboard", feature 1); every method returns a ResultArgs with an explicit status and a
    /// catalog message.
    /// </summary>
    public interface IDashboardService
    {
        /// <summary>Returns the dashboard of the signed-in user's parish: the sections the role may read, the parish logo and the latest announcements.</summary>
        /// <returns>ResultArgs containing a DashboardResult.</returns>
        Task<ResultArgs> GetDashboardAsync();

        /// <summary>Returns one banner of the parish as an image file.</summary>
        /// <param name="bannerId">The banner identifier.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetBannerAsync(int bannerId);

        /// <summary>
        /// Returns the clock of the dashboard: the server time and the time zone of the parish's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the dashboard show the parish's own day, whatever the clock and the zone of the browser are.
        /// Request Flow: DashboardController.GetParishClock() -> IDashboardService.GetParishClockAsync() -> IDashboardRepository.GetTimeZoneIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The time is the server's; the zone is null when the diocese has none (the client then uses the zone of the browser with the server time).
        /// Repository Interaction: Calls IDashboardRepository.GetTimeZoneIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a ParishClockResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the clock.</returns>
        Task<ResultArgs> GetParishClockAsync();
    }
}
