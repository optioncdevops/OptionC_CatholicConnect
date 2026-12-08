namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.JobAlert
{
    /// <summary>
    /// Data access of the job alerts of the signed-in Job Seeker (phase JP6, JobPortal.usp_JobAlert_Manage, script 728). The account is always
    /// UserContextData.UserId; another account's alert is never reached.
    /// </summary>
    public interface IJobAlertRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every alert of the account (at most 10, newest first) with the summary of its filters.
        /// </summary>
        /// <returns>The alerts.</returns>
        Task<List<JobAlertRowResult>> GetJobAlertsAsync();

        /// <summary>
        /// Reads one alert of the account with its type ids.
        /// </summary>
        /// <param name="id">The alert id.</param>
        /// <returns>The alert, or null when it is not the account's.</returns>
        Task<JobAlertDetailResult?> GetJobAlertAsync(int id);

        /// <summary>
        /// Reads one page of the jobs an alert of the account sent that are visible now, and marks the alert's unread notices read.
        /// </summary>
        /// <param name="query">The alert and the paging.</param>
        /// <returns>The alert (null when it is not the account's) and the page.</returns>
        Task<JobAlertJobsResult> GetJobAlertJobsAsync(JobAlertJobsQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts an alert of the account.
        /// </summary>
        /// <param name="input">The name, the frequency and the filters.</param>
        /// <returns>The new id, or a negative AlertStatus code.</returns>
        Task<AlertResult> AddJobAlertAsync(JobAlertDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an alert of the account.
        /// </summary>
        /// <param name="input">The alert id, the name, the frequency and the filters.</param>
        /// <returns>1, or a negative AlertStatus code.</returns>
        Task<AlertResult> UpdateJobAlertAsync(JobAlertUpdateDTO input);

        /// <summary>
        /// Pauses or resumes an alert of the account.
        /// </summary>
        /// <param name="input">The alert id and the pause flag.</param>
        /// <returns>1, or a negative AlertStatus code.</returns>
        Task<AlertResult> SetJobAlertPausedAsync(JobAlertPauseDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an alert of the account with its notices and sent rows.
        /// </summary>
        /// <param name="id">The alert id.</param>
        /// <returns>1, or a negative AlertStatus code.</returns>
        Task<AlertResult> DeleteJobAlertAsync(int id);

        #endregion DELETE Methods
    }
}
