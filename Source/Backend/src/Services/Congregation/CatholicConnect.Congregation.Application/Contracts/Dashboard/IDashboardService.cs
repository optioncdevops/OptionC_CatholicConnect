namespace CatholicConnect.Congregation.Application.Contracts.Dashboard
{
    /// <summary>
    /// The dashboard of the Congregation portal.
    /// </summary>
    public interface IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard counts in the token's scope.
        /// </summary>
        /// <returns>ResultArgs containing a DashboardResult.</returns>
        Task<ResultArgs> GetDashboardAsync();

        #endregion GET Methods
    }
}
