namespace CatholicConnect.Institution.Application.Contracts.Dashboard
{
    /// <summary>
    /// The Dashboard of the Institution portal (feature 1; Institutions phase IN3 item IN3-7): the counts of the token's institution.
    /// </summary>
    public interface IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the counts of the token's institution.
        /// </summary>
        /// <returns>ResultArgs containing a DashboardResult.</returns>
        Task<ResultArgs> GetDashboardAsync();

        #endregion GET Methods
    }
}
