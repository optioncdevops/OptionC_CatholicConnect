namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Dashboard
{
    /// <summary>
    /// Data access of the dashboards (phase JP9): JobPortal.usp_Dashboard_Manage. The account is always UserContextData.UserId; the procedure re-reads the role
    /// and the unit from it.
    /// </summary>
    public interface IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the poster dashboard of the signed-in account's unit.
        /// </summary>
        /// <returns>The Result and the dashboard (null when refused).</returns>
        Task<DashboardReadResult<PosterDashboardResult>> GetPosterDashboardAsync();

        /// <summary>
        /// Reads the seeker dashboard of the signed-in account, with the completeness items (the percent is worked out by the service).
        /// </summary>
        /// <returns>The Result and the dashboard (null when refused).</returns>
        Task<DashboardReadResult<SeekerDashboardResult>> GetSeekerDashboardAsync();

        #endregion GET Methods
    }
}
