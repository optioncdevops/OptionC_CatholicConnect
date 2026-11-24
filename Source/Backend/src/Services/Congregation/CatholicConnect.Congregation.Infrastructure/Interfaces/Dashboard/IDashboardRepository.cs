namespace CatholicConnect.Congregation.Infrastructure.Interfaces.Dashboard
{
    /// <summary>
    /// Data access of the Dashboard of the Congregation portal (Congregation.usp_Portal_Manage action 1), in the token's scope.
    /// </summary>
    public interface IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the dashboard counts in the token's scope.
        /// </summary>
        /// <returns>The counts.</returns>
        Task<DashboardResult> GetDashboardAsync();

        #endregion GET Methods
    }
}
