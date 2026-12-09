namespace CatholicConnect.JobPortal.Application.Services.SavedJob
{
    /// <summary>
    /// Saved Jobs and Recently Viewed of the signed-in Job Seeker (phase JP4, PHASE.md D4-5, D4-6; JP-D15).
    /// Service Responsibility:
    /// - Owns the ResultArgs of Saved Jobs and Recently Viewed: maps the procedure outcomes (SeekerJobStatus) to catalog messages. Save and unsave are idempotent;
    ///   the lists show only the jobs the seeker may see now.
    /// </summary>
    public class SavedJobService(ISavedJobRepository repository, UserContextData userContext, ILogger<SavedJobService> logger): ISavedJobService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of Saved Jobs.
        /// </summary>
        /// <remarks>
        /// Purpose: The Saved Jobs page.
        /// Request Flow: SavedJobController.GetSavedJobs() -> SavedJobService.GetSavedJobsAsync() -> ISavedJobRepository.GetSavedJobsAsync().
        /// Validation Details: SeekerPageQueryDTOValidator ran before the action (page size at most 50).
        /// Business Logic: Newest saved first; a saved job hidden now stays stored and is not listed.
        /// Response Details: Success with "Data retrieved successfully." and the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>ResultArgs with a PagedResult of SavedJobCardResult.</returns>
        public async Task<ResultArgs> GetSavedJobsAsync(SeekerPageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetSavedJobsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.SavedJobFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of Recently Viewed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Recently Viewed page.
        /// Request Flow: SavedJobController.GetRecentlyViewed() -> SavedJobService.GetRecentlyViewedAsync() -> ISavedJobRepository.GetRecentlyViewedAsync().
        /// Validation Details: SeekerPageQueryDTOValidator ran before the action (page size at most 50).
        /// Business Logic: Newest viewed first; only the jobs visible now (at most the newest 50 views are kept).
        /// Response Details: Success with "Data retrieved successfully." and the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>ResultArgs with a PagedResult of ViewedJobCardResult.</returns>
        public async Task<ResultArgs> GetRecentlyViewedAsync(SeekerPageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetRecentlyViewedAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.SavedJobFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves a visible job.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save toggle on the job card and the job page (D4-5).
        /// Request Flow: SavedJobController.SaveJob() -> SavedJobService.SaveJobAsync() -> ISavedJobRepository.SaveJobAsync().
        /// Business Logic: Saving twice keeps one row; a job the seeker may not see answers NotFound; at most 200 saved jobs, counted under a lock.
        /// Response Details: Success with "Job saved successfully."; NotFound with "Job not found."; UnprocessableEntity (the limit); Forbidden;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>ResultArgs with the job id, or the refusal.</returns>
        public async Task<ResultArgs> SaveJobAsync(int jobId)
        {
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveJobAsync(jobId);
                (result.StatusCode, result.StatusMessage) = (SeekerJobStatus)saved.Result switch
                {
                    SeekerJobStatus.Done => (ErrorCodes.Success, JobPortalMessages.JobSaved),
                    SeekerJobStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    SeekerJobStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerJobStatus.SavedLimit => (ErrorCodes.UnprocessableEntity, JobPortalMessages.SavedJobLimitReached),
                    SeekerJobStatus.AnswersInvalid or SeekerJobStatus.ResumeRequired or SeekerJobStatus.CoverLetterRequired or SeekerJobStatus.AlreadyApplied
                        or SeekerJobStatus.NotWithdrawable or SeekerJobStatus.NotClicked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)SeekerJobStatus.Done ? jobId : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.SavedJobFailed, userContext.UserId, jobId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unsaves a job.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save toggle and the Saved Jobs page (D4-5).
        /// Request Flow: SavedJobController.UnsaveJob() -> SavedJobService.UnsaveJobAsync() -> ISavedJobRepository.UnsaveJobAsync().
        /// Business Logic: A job not saved answers success; no visibility check (the seeker removes an own row).
        /// Response Details: Success with "Job removed from your saved jobs."; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>ResultArgs with the job id, or the refusal.</returns>
        public async Task<ResultArgs> UnsaveJobAsync(int jobId)
        {
            var result = new ResultArgs();
            try
            {
                var removed = await repository.UnsaveJobAsync(jobId);
                (result.StatusCode, result.StatusMessage) = (SeekerJobStatus)removed.Result switch
                {
                    SeekerJobStatus.Done => (ErrorCodes.Success, JobPortalMessages.JobUnsaved),
                    SeekerJobStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerJobStatus.NotFound or SeekerJobStatus.AnswersInvalid or SeekerJobStatus.ResumeRequired or SeekerJobStatus.CoverLetterRequired
                        or SeekerJobStatus.AlreadyApplied or SeekerJobStatus.NotWithdrawable or SeekerJobStatus.SavedLimit or SeekerJobStatus.NotClicked => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                };
                result.ResultData = removed.Result == (int)SeekerJobStatus.Done ? jobId : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.SavedJobFailed, userContext.UserId, jobId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
