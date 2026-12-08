namespace CatholicConnect.Institution.Infrastructure.Interfaces.Dashboard
{
    /// <summary>
    /// Data access of the Dashboard of the Institution portal (Institutions phase IN3, item IN3-7) through Institution.usp_Dashboard_Get (script 733).
    /// </summary>
    public interface IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the counts of the token's institution.
        /// </summary>
        /// <returns>The counts.</returns>
        Task<DashboardResult> GetDashboardAsync();

        #endregion GET Methods
    }
}
