namespace CatholicConnect.JobPortal.Application.Contracts.JobAlert
{
    /// <summary>
    /// The job alerts of the signed-in Job Seeker and the jobs each alert found (phase JP6, PHASE.md A1, A3, D6-1 to D6-4). Another account's alert answers 404.
    /// </summary>
    public interface IJobAlertService
    {
        #region GET Methods

        /// <summary>
        /// Returns every alert of the seeker (at most 10, newest first) with the summary of its filters.
        /// </summary>
        /// <returns>ResultArgs with a list of JobAlertRowResult.</returns>
        Task<ResultArgs> GetJobAlertsAsync();

        /// <summary>
        /// Returns one alert of the seeker with its filters as ids.
        /// </summary>
        /// <param name="id">The alert id.</param>
        /// <returns>ResultArgs with a JobAlertDetailResult, or NotFound.</returns>
        Task<ResultArgs> GetJobAlertAsync(int id);

        /// <summary>
        /// Returns one page of the jobs an alert of the seeker found that are visible now, and marks the alert's notices read.
        /// </summary>
        /// <param name="query">The alert and the paging.</param>
        /// <returns>ResultArgs with a JobAlertJobsResult, or NotFound.</returns>
        Task<ResultArgs> GetJobAlertJobsAsync(JobAlertJobsQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new alert of the seeker.
        /// </summary>
        /// <param name="input">The name, the frequency and the filters.</param>
        /// <returns>ResultArgs with { id }, or the refusal.</returns>
        Task<ResultArgs> AddJobAlertAsync(JobAlertDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an alert of the seeker.
        /// </summary>
        /// <param name="input">The alert id, the name, the frequency and the filters.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateJobAlertAsync(JobAlertUpdateDTO input);

        /// <summary>
        /// Pauses or resumes an alert of the seeker.
        /// </summary>
        /// <param name="input">The alert id and the pause flag.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetJobAlertPausedAsync(JobAlertPauseDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an alert of the seeker with its notices and the jobs it sent.
        /// </summary>
        /// <param name="id">The alert id.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteJobAlertAsync(int id);

        #endregion DELETE Methods
    }
}
