namespace CatholicConnect.Seminary.Infrastructure.Interfaces.Dashboard
{
    /// <summary>
    /// Data access of the Dashboard (module 1; Seminary.usp_Dashboard_Manage, script 643). The seminary and the caller always come from UserContextData; only an active staff member of
    /// the seminary gets data (checked in SQL Server).
    /// </summary>
    public interface IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Dashboard of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard page.
        /// Request Flow: DashboardService.GetDashboardAsync() -> IDashboardRepository.GetDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Read only; the window and list sizes are DashboardLimits.
        /// Repository Interaction: StoredProcedure.DashboardManage, ActionId DefaultNumber.One (seven result sets).
        /// Response Details: The Dashboard.
        /// </remarks>
        /// <returns>The Dashboard.</returns>
        Task<DashboardResult> GetDashboardAsync();

        #endregion GET Methods
    }
}
