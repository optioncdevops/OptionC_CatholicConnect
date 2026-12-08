namespace CatholicConnect.JobPortal.Application.Contracts.Dashboard
{
    /// <summary>
    /// The dashboards of the Job Portal roles (phase JP9, PHASE.md B1, B2, D9-1): one action per role, the role checked again by the procedure.
    /// </summary>
    public interface IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the poster dashboard of the signed-in account's unit.
        /// </summary>
        /// <returns>ResultArgs with a PosterDashboardResult, or Forbidden.</returns>
        Task<ResultArgs> GetPosterDashboardAsync();

        /// <summary>
        /// Returns the seeker dashboard of the signed-in account with the profile completeness.
        /// </summary>
        /// <returns>ResultArgs with a SeekerDashboardResult, or Forbidden.</returns>
        Task<ResultArgs> GetSeekerDashboardAsync();

        #endregion GET Methods
    }
}
