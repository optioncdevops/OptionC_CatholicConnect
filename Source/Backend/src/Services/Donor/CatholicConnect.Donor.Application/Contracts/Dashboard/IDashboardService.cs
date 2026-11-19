namespace CatholicConnect.Donor.Application.Contracts.Dashboard
{
    /// <summary>
    /// Business logic of the Donor, Admin and Super Admin dashboards and the donor's notification bell (Donor phase 7, PHASE.md 2.2; items
    /// D-A.15, D-A.16).
    /// </summary>
    public interface IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Donor dashboard of the signed-in donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor dashboard.
        /// Request Flow: DashboardController.GetDonorDashboard() -> IDashboardService.GetDonorDashboardAsync() -> IDashboardRepository.GetDonorDashboardAsync().
        /// Validation Details: None.
        /// Business Logic: The donor is the token's user.
        /// Repository Interaction: Calls IDashboardRepository.GetDonorDashboardAsync().
        /// Response Details: Success with a DonorDashboardResult; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the dashboard.</returns>
        Task<ResultArgs> GetDonorDashboardAsync();

        /// <summary>
        /// Returns the Admin dashboard of the token's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admin dashboard.
        /// Request Flow: DashboardController.GetAdminDashboard() -> IDashboardService.GetAdminDashboardAsync() -> IDashboardRepository.GetAdminDashboardAsync().
        /// Validation Details: None.
        /// Business Logic: The organisation is the token's.
        /// Repository Interaction: Calls IDashboardRepository.GetAdminDashboardAsync().
        /// Response Details: Success with an AdminDashboardResult; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the dashboard.</returns>
        Task<ResultArgs> GetAdminDashboardAsync();

        /// <summary>
        /// Returns the Super Admin organisation counters.
        /// </summary>
        /// <remarks>
        /// Purpose: The Super Admin dashboard.
        /// Request Flow: DashboardController.GetSuperAdminDashboard() -> IDashboardService.GetSuperAdminDashboardAsync() -> IDashboardRepository.GetSuperAdminDashboardAsync().
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Calls IDashboardRepository.GetSuperAdminDashboardAsync().
        /// Response Details: Success with a SuperAdminDashboardResult; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the counters.</returns>
        Task<ResultArgs> GetSuperAdminDashboardAsync();

        /// <summary>
        /// Returns the signed-in donor's notification bell.
        /// </summary>
        /// <remarks>
        /// Purpose: The unread group invitations.
        /// Request Flow: DashboardController.GetNotifications() -> IDashboardService.GetNotificationsAsync() -> IDashboardRepository.GetNotificationsAsync().
        /// Validation Details: None.
        /// Business Logic: The donor is the token's user.
        /// Repository Interaction: Calls IDashboardRepository.GetNotificationsAsync().
        /// Response Details: Success with a DashboardNotificationResult; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the notifications.</returns>
        Task<ResultArgs> GetNotificationsAsync();

        #endregion GET Methods
    }
}
