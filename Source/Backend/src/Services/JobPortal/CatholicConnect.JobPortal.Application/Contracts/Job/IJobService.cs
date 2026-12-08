namespace CatholicConnect.JobPortal.Application.Contracts.Job
{
    /// <summary>
    /// Business contract of the jobs of the poster's unit (phase JP1a): the job form options, My Jobs, one job, its cover photo and job-description file, save,
    /// publish, close, reopen, duplicate and delete. Every outcome carries an explicit status code and a catalog message (rule 0.27).
    /// </summary>
    public interface IJobService
    {
        #region GET Methods

        /// <summary>
        /// Returns the options of the job form: what the poster may hire for and the lookups.
        /// </summary>
        /// <returns>ResultArgs with a JobOptionsResult, or Forbidden for an account that is not a current Poster.</returns>
        Task<ResultArgs> GetJobOptionsAsync();

        /// <summary>
        /// Returns one page of My Jobs.
        /// </summary>
        /// <param name="query">The paging, search, sort and state filter.</param>
        /// <returns>ResultArgs with a PagedResult of JobListResult.</returns>
        Task<ResultArgs> GetMyJobsAsync(JobQueryDTO query);

        /// <summary>
        /// Returns one job of the poster's unit.
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with the JobResult, or NotFound.</returns>
        Task<ResultArgs> GetJobAsync(int id);

        /// <summary>
        /// Returns the cover photo of a job of the poster's unit.
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        Task<ResultArgs> GetJobCoverAsync(int id);

        /// <summary>
        /// Returns the job-description file of a job of the poster's unit.
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        Task<ResultArgs> GetJobFileAsync(int id);

        /// <summary>
        /// Returns the application form of a job of the poster's unit: whether it is locked, its questions and their options (phase JP1b).
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with the JobFormResult, or NotFound.</returns>
        Task<ResultArgs> GetJobFormAsync(int id);

        /// <summary>
        /// Returns the audience of a job of the poster's unit: OpenToMovers, whether the poster may choose any place, the places with their names (phase JP2), the
        /// groups with their names and the active kinds of group (phase JP8).
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with the JobAudienceResult, or NotFound.</returns>
        Task<ResultArgs> GetJobAudienceAsync(int id);

        /// <summary>
        /// Returns one page of the places the poster may choose for an audience: dioceses, deaneries (vicariates) or parishes, searched by name (phase JP2).
        /// </summary>
        /// <param name="query">The kind of place, the optional diocese, the paging and the search.</param>
        /// <returns>ResultArgs with a PagedResult of AudiencePlaceResult.</returns>
        Task<ResultArgs> GetAudiencePlacesAsync(AudiencePlaceQueryDTO query);

        /// <summary>
        /// Returns one page of the groups of one kind (ministry bodies or congregations) the poster may choose for an audience, searched by name (phase JP8).
        /// </summary>
        /// <param name="query">The kind of group, the optional diocese, the paging and the search.</param>
        /// <returns>ResultArgs with a PagedResult of AudienceGroupResult, or UnprocessableEntity for a kind without choices, or Forbidden.</returns>
        Task<ResultArgs> GetAudienceGroupsAsync(AudienceGroupQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new Draft, or, for a JobUpdateDTO, changes a Draft, Scheduled or Open job.
        /// </summary>
        /// <param name="input">The job fields; a JobUpdateDTO names the job to change.</param>
        /// <returns>ResultArgs with the new job id (Created) or Success, or the refusal.</returns>
        Task<ResultArgs> SaveJobAsync(JobDTO input);

        /// <summary>
        /// Publishes a Draft now or on a later moment, or re-schedules a Scheduled job.
        /// </summary>
        /// <param name="input">The job and the publish moment.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> PublishJobAsync(JobPublishDTO input);

        /// <summary>
        /// Closes a Scheduled or Open job.
        /// </summary>
        /// <param name="input">The job.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> CloseJobAsync(JobIdDTO input);

        /// <summary>
        /// Reopens a Closed job with a new closing date.
        /// </summary>
        /// <param name="input">The job and the new closing date.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> ReopenJobAsync(JobReopenDTO input);

        /// <summary>
        /// Duplicates a job as a new Draft, with copies of its files.
        /// </summary>
        /// <param name="input">The job.</param>
        /// <returns>ResultArgs with the new job id (Created), or the refusal.</returns>
        Task<ResultArgs> DuplicateJobAsync(JobIdDTO input);

        /// <summary>
        /// Stores the cover photo of a job, replacing the one it had.
        /// </summary>
        /// <param name="input">The job and the image.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> SaveJobCoverAsync(JobCoverDTO input);

        /// <summary>
        /// Stores the job-description file of a job, replacing the one it had.
        /// </summary>
        /// <param name="input">The job and the PDF.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> SaveJobFileAsync(JobDescriptionFileDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the application form of a Draft, Scheduled or Open job, replacing its questions; a locked form takes only unchanged questions and new optional
        /// ones (phase JP1b).
        /// </summary>
        /// <param name="input">The job and its questions.</param>
        /// <returns>ResultArgs with Success, or the refusal (NotFound, Forbidden, Conflict for a Closed job or a locked form, UnprocessableEntity).</returns>
        Task<ResultArgs> SaveJobFormAsync(JobFormDTO input);

        /// <summary>
        /// Saves the audience of a Draft, Scheduled or Open job, replacing its places and storing OpenToMovers (phase JP2).
        /// </summary>
        /// <param name="input">The job, the flag and its places.</param>
        /// <returns>ResultArgs with Success, or the refusal (NotFound, Forbidden, Conflict for a Closed job, UnprocessableEntity).</returns>
        Task<ResultArgs> SaveJobAudienceAsync(JobAudienceDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a Draft and its files.
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> DeleteJobAsync(int id);

        /// <summary>
        /// Removes the cover photo of a job.
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with Success, or NotFound.</returns>
        Task<ResultArgs> DeleteJobCoverAsync(int id);

        /// <summary>
        /// Removes the job-description file of a job.
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with Success, or NotFound.</returns>
        Task<ResultArgs> DeleteJobFileAsync(int id);

        #endregion DELETE Methods
    }
}
