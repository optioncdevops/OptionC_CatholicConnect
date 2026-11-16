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
    }
}
