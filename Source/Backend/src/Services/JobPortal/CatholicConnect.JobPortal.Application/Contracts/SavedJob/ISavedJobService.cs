namespace CatholicConnect.JobPortal.Application.Contracts.SavedJob
{
    /// <summary>
    /// Business contract of Saved Jobs and Recently Viewed (phase JP4, D4-5, D4-6) of the signed-in Job Seeker.
    /// </summary>
    public interface ISavedJobService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of Saved Jobs.
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>ResultArgs with a PagedResult of SavedJobCardResult.</returns>
        Task<ResultArgs> GetSavedJobsAsync(SeekerPageQueryDTO query);

        /// <summary>
        /// Returns one page of Recently Viewed.
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>ResultArgs with a PagedResult of ViewedJobCardResult.</returns>
        Task<ResultArgs> GetRecentlyViewedAsync(SeekerPageQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves a visible job (idempotent).
        /// </summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>ResultArgs with the job id, or the refusal.</returns>
        Task<ResultArgs> SaveJobAsync(int jobId);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unsaves a job (idempotent).
        /// </summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>ResultArgs with the job id, or the refusal.</returns>
        Task<ResultArgs> UnsaveJobAsync(int jobId);

        #endregion DELETE Methods
    }
}
