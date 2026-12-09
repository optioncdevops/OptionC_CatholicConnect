namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Job
{
    /// <summary>
    /// Data access of the jobs of the poster's unit: JobPortal.usp_Job_Manage (script 691). Every call is scoped by the procedure to the unit of the signed-in account
    /// (UserContextData.UserId through JobPortal.fn_PosterUnit); a job of another unit is not found.
    /// </summary>
    public interface IJobRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the options of the job form (ActionId 12): what the poster may hire for and the lookups.
        /// </summary>
        /// <returns>The options; HiringUnits is empty when the account is not a current Poster.</returns>
        Task<JobOptionsResult> GetJobOptionsAsync();

        /// <summary>
        /// Reads one page of My Jobs with the total count (ActionId 5).
        /// </summary>
        /// <param name="query">The paging, search, sort and state filter.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<JobListResult>> GetMyJobsAsync(JobQueryDTO query);

        /// <summary>
        /// Reads one job of the poster's unit with its skills, languages and requirements (ActionId 4).
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>The job, or null when it is not a job of the poster's unit.</returns>
        Task<JobResult?> GetJobAsync(int id);

        /// <summary>
        /// Reads the application form of a job of the poster's unit: whether it is locked, its questions and their options (usp_JobForm_Manage ActionId 1).
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>The form, or null when it is not a job of the poster's unit.</returns>
        Task<JobFormResult?> GetJobFormAsync(int id);

        /// <summary>
        /// Reads the audience of a job of the poster's unit: the job (OpenToMovers, AnyPlace), then its places with their names, its groups with their names and the
        /// active kinds of group (usp_JobAudience_Manage ActionId 1).
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>The audience, or null when it is not a job of the poster's unit.</returns>
        Task<JobAudienceResult?> GetJobAudienceAsync(int id);

        /// <summary>
        /// Reads one page of the places the poster may choose for an audience, with the total count (usp_JobAudience_Manage ActionId 3).
        /// </summary>
        /// <param name="query">The kind of place, the optional diocese, the paging and the name-prefix search.</param>
        /// <returns>The page; empty when the account is not a current Poster.</returns>
        Task<PagedResult<AudiencePlaceResult>> GetAudiencePlacesAsync(AudiencePlaceQueryDTO query);

        /// <summary>
        /// Reads one page of the groups of one kind the poster may choose for an audience, with the Result code and the total count (usp_JobAudience_Manage
        /// ActionId 4, phase JP8).
        /// </summary>
        /// <param name="query">The kind of group, the optional diocese, the paging and the name-prefix search.</param>
        /// <returns>The Result code and the page.</returns>
        Task<AudienceGroupPageResult> GetAudienceGroupsAsync(AudienceGroupQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a Draft (ActionId 1) or, for a JobUpdateDTO, updates the job (ActionId 2), with its lists.
        /// </summary>
        /// <param name="input">The job fields, already sanitised; a JobUpdateDTO names the job to update.</param>
        /// <returns>The outcome: the new id (insert) or 1 (update), or a negative JobManageStatus.</returns>
        Task<JobManageResult> SaveJobAsync(JobDTO input);

        /// <summary>
        /// Publishes a Draft or re-schedules a Scheduled job (ActionId 6).
        /// </summary>
        /// <param name="input">The job and the publish moment (null for now).</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        Task<JobManageResult> PublishJobAsync(JobPublishDTO input);

        /// <summary>
        /// Closes a Scheduled or Open job (ActionId 7).
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        Task<JobManageResult> CloseJobAsync(int id);

        /// <summary>
        /// Reopens a Closed job with a new closing date (ActionId 8).
        /// </summary>
        /// <param name="input">The job and the new closing date.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        Task<JobManageResult> ReopenJobAsync(JobReopenDTO input);

        /// <summary>
        /// Duplicates a job as a new Draft without its files (ActionId 9).
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>The new id with the source's file names, or a negative JobManageStatus.</returns>
        Task<JobManageResult> DuplicateJobAsync(int id);

        /// <summary>
        /// Sets or removes the cover photo (ActionId 10) or the job-description file (ActionId 11) of a job.
        /// </summary>
        /// <param name="input">The job, the kind of file, the stored name (null removes it) and the shown title.</param>
        /// <returns>The outcome: 1 with the replaced file name, or a negative JobManageStatus.</returns>
        Task<JobManageResult> SetJobFileAsync(JobStoredFileDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Replaces the application form of a job with the question set sent (usp_JobForm_Manage ActionId 2, one transaction).
        /// </summary>
        /// <param name="input">The job and its questions.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        Task<JobManageResult> SaveJobFormAsync(JobFormDTO input);

        /// <summary>
        /// Replaces the audience of a job with the place and group sets sent and stores the OpenToMovers flag (usp_JobAudience_Manage ActionId 2, one transaction).
        /// </summary>
        /// <param name="input">The job, the flag and its places.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        Task<JobManageResult> SaveJobAudienceAsync(JobAudienceDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a Draft (soft, ActionId 3).
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>The outcome: 1 with the job's file names, or a negative JobManageStatus.</returns>
        Task<JobManageResult> DeleteJobAsync(int id);

        #endregion DELETE Methods
    }
}
