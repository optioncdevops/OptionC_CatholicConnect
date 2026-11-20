namespace CatholicConnect.Donor.Infrastructure.Interfaces.Dashboard
{
    /// <summary>
    /// Data access of the dashboards and the donor's notification bell (Donor.usp_Dashboard_Manage, script 039). The user and the organisation
    /// are passed by the service from UserContextData.
    /// </summary>
    public interface IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the Donor dashboard of one donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The totals, the recent donations and commitments and the event invitations of the Donor dashboard.
        /// Request Flow: DashboardService.GetDonorDashboardAsync() -> IDashboardRepository.GetDonorDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: In the procedure.
        /// Repository Interaction: Donor.usp_Dashboard_Manage ActionId 1 (4 result sets).
        /// Response Details: A DonorDashboardResult.
        /// </remarks>
        /// <param name="userId">The donor (the token's user).</param>
        /// <returns>The dashboard.</returns>
        Task<DonorDashboardResult> GetDonorDashboardAsync(int userId);

        /// <summary>
        /// Returns the Admin dashboard of one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The funds, counts, events, top donors and chart of the Admin dashboard.
        /// Request Flow: DashboardService.GetAdminDashboardAsync() -> IDashboardRepository.GetAdminDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: In the procedure.
        /// Repository Interaction: Donor.usp_Dashboard_Manage ActionId 2 (7 result sets).
        /// Response Details: An AdminDashboardResult.
        /// </remarks>
        /// <param name="organizationId">The organisation (the token's).</param>
        /// <returns>The dashboard.</returns>
        Task<AdminDashboardResult> GetAdminDashboardAsync(int organizationId);

        /// <summary>
        /// Returns the Super Admin organisation counters.
        /// </summary>
        /// <remarks>
        /// Purpose: The counters of the Super Admin dashboard.
        /// Request Flow: DashboardService.GetSuperAdminDashboardAsync() -> IDashboardRepository.GetSuperAdminDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: In the procedure.
        /// Repository Interaction: Donor.usp_Dashboard_Manage ActionId 3.
        /// Response Details: A SuperAdminDashboardResult.
        /// </remarks>
        /// <returns>The counters.</returns>
        Task<SuperAdminDashboardResult> GetSuperAdminDashboardAsync();

        /// <summary>
        /// Returns the notification bell of one donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor's unread group invitations.
        /// Request Flow: DashboardService.GetNotificationsAsync() -> IDashboardRepository.GetNotificationsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: In the procedure.
        /// Repository Interaction: Donor.usp_Dashboard_Manage ActionId 4 (2 result sets).
        /// Response Details: A DashboardNotificationResult.
        /// </remarks>
        /// <param name="userId">The donor (the token's user).</param>
        /// <returns>The notifications.</returns>
        Task<DashboardNotificationResult> GetNotificationsAsync(int userId);

        #endregion GET Methods
    }
}
