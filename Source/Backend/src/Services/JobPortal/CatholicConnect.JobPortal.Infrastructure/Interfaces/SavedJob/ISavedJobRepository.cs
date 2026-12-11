namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.SavedJob
{
    /// <summary>
    /// Data access of Saved Jobs and Recently Viewed (phase JP4): JobPortal.usp_SavedJob_Manage (script 710), always for the signed-in account.
    /// </summary>
    public interface ISavedJobRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of Saved Jobs, newest saved first, with the total count (ActionId 3).
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>The page of saved job cards (only the jobs visible now).</returns>
        Task<PagedResult<SavedJobCardResult>> GetSavedJobsAsync(SeekerPageQueryDTO query);

        /// <summary>
        /// Reads one page of Recently Viewed, newest first, with the total count (ActionId 4).
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>The page of viewed job cards (only the jobs visible now).</returns>
        Task<PagedResult<ViewedJobCardResult>> GetRecentlyViewedAsync(SeekerPageQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves a visible job; saving twice keeps one row (ActionId 1).
        /// </summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The outcome (SeekerJobStatus).</returns>
        Task<SeekerResult> SaveJobAsync(int jobId);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unsaves a job; a job not saved answers done (ActionId 2).
        /// </summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The outcome (SeekerJobStatus).</returns>
        Task<SeekerResult> UnsaveJobAsync(int jobId);

        #endregion DELETE Methods
    }
}
