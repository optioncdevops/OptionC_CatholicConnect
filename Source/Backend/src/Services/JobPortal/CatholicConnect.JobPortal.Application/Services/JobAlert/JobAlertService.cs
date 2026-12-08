namespace CatholicConnect.JobPortal.Application.Services.JobAlert
{
    /// <summary>
    /// The job alerts of the signed-in Job Seeker and the jobs each alert found (phase JP6, PHASE.md A1, A3, D6-1 to D6-4, D6-7).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the alert actions: maps every AlertStatus of JobPortal.usp_JobAlert_Manage to its status and catalog text. The account is the
    ///   token's (the repository reads UserContextData); another account's alert answers 404 "Job alert not found." like an unknown id. Alert Jobs lists only the
    ///   jobs the seeker may see now (fn_VisibleJob in the procedure).
    /// </summary>
    public class JobAlertService(IJobAlertRepository repository, UserContextData userContext, ILogger<JobAlertService> logger): IJobAlertService
    {
        #region GET Methods

        /// <summary>
        /// Returns every alert of the seeker with the summary of its filters.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Alerts page (A1).
        /// Request Flow: JobAlertController.GetJobAlerts() -> JobAlertService.GetJobAlertsAsync() -> IJobAlertRepository.GetJobAlertsAsync().
        /// Business Logic: At most JobAlertLimits.AlertsMax rows, newest first; nextRunAt is null while paused; unreadCount is the new jobs of the alert's unread
        /// notices.
        /// Response Details: Success with "Data retrieved successfully." and the list; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with a list of JobAlertRowResult.</returns>
        public async Task<ResultArgs> GetJobAlertsAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetJobAlertsAsync();
                (result.StatusCode, result.StatusMessage) = (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobAlertFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one alert of the seeker with its filters as ids.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Alert form (A1).
        /// Request Flow: JobAlertController.GetJobAlert() -> JobAlertService.GetJobAlertAsync() -> IJobAlertRepository.GetJobAlertAsync().
        /// Business Logic: Another account's alert answers NotFound like an unknown id (D6-1).
        /// Response Details: Success with "Data retrieved successfully."; NotFound with "Job alert not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The alert id.</param>
        /// <returns>ResultArgs with a JobAlertDetailResult, or NotFound.</returns>
        public async Task<ResultArgs> GetJobAlertAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var alert = await repository.GetJobAlertAsync(id);
                (result.StatusCode, result.StatusMessage) = alert is null ? (ErrorCodes.NotFound, JobPortalMessages.JobAlertNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = alert;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobAlertFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the jobs an alert of the seeker found that are visible now.
        /// </summary>
        /// <remarks>
        /// Purpose: Alert Jobs (A3), opened from the alert list or a kind-9 notice.
        /// Request Flow: JobAlertController.GetJobAlertJobs() -> JobAlertService.GetJobAlertJobsAsync() -> IJobAlertRepository.GetJobAlertJobsAsync().
        /// Validation Details: JobAlertJobsQueryDTOValidator ran before the action (id above 0, page size at most 50).
        /// Business Logic: A job found earlier that is no longer visible (closed, deleted, audience changed, the seeker moved) is not listed (D6-1); the same call
        /// marks the alert's unread kind-9 notices read (D6-7). Another account's alert answers NotFound.
        /// Response Details: Success with "Data retrieved successfully." and { alert, page }; NotFound with "Job alert not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The alert and the paging.</param>
        /// <returns>ResultArgs with a JobAlertJobsResult, or NotFound.</returns>
        public async Task<ResultArgs> GetJobAlertJobsAsync(JobAlertJobsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var jobs = await repository.GetJobAlertJobsAsync(query);
                (result.StatusCode, result.StatusMessage) = jobs.Alert is null ? (ErrorCodes.NotFound, JobPortalMessages.JobAlertNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = jobs.Alert is null ? null : jobs;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobAlertFailed, userContext.UserId, query.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new alert of the seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Alert and Save As Alert of Find Jobs (A1).
        /// Request Flow: JobAlertController.AddJobAlert() -> JobAlertService.AddJobAlertAsync() -> IJobAlertRepository.AddJobAlertAsync().
        /// Validation Details: JobAlertDTOValidator ran before the action (name 1 to 100, Daily or Weekly, search up to 100, the filter shapes); the body is at most
        /// 16 KB ([RequestSizeLimit]).
        /// Business Logic: The procedure checks each id live (-3), at most 10 alerts per account (-8) and the name unique per account (-7) under the account row
        /// lock. A new alert never sends the jobs published before it (D6-4).
        /// Response Details: Created with "Job alert saved." and { id }; Conflict with "You already have an alert with this name."; UnprocessableEntity with
        /// "Some filters are not valid. Check them and try again." or "You can have at most 10 job alerts."; Forbidden with "This page is for job seekers.";
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The name, the frequency and the filters.</param>
        /// <returns>ResultArgs with { id }, or the refusal.</returns>
        public async Task<ResultArgs> AddJobAlertAsync(JobAlertDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.AddJobAlertAsync(input);
                (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, JobPortalMessages.JobAlertSaved) : (AlertStatus)saved.Result switch
                {
                    AlertStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    AlertStatus.FilterInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.JobAlertFiltersInvalid),
                    AlertStatus.NameTaken => (ErrorCodes.Conflict, JobPortalMessages.JobAlertNameTaken),
                    AlertStatus.LimitReached => (ErrorCodes.UnprocessableEntity, JobPortalMessages.JobAlertLimitReached),
                    AlertStatus.NotFound or AlertStatus.LeaseHeld or AlertStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result > 0 ? new JobAlertSavedResult { Id = saved.Result } : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobAlertFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an alert of the seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Alert (A1).
        /// Request Flow: JobAlertController.UpdateJobAlert() -> JobAlertService.UpdateJobAlertAsync() -> IJobAlertRepository.UpdateJobAlertAsync().
        /// Validation Details: JobAlertUpdateDTOValidator ran before the action (the rules of a new alert and an id above 0); at most 16 KB.
        /// Business Logic: Another account's alert answers NotFound; a changed frequency re-computes the next run; the jobs already sent stay sent.
        /// Response Details: Success with "Job alert updated."; NotFound with "Job alert not found."; Conflict (name taken); UnprocessableEntity (filters);
        /// Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The alert id, the name, the frequency and the filters.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateJobAlertAsync(JobAlertUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.UpdateJobAlertAsync(input);
                (result.StatusCode, result.StatusMessage) = (AlertStatus)saved.Result switch
                {
                    AlertStatus.Done => (ErrorCodes.Success, JobPortalMessages.JobAlertUpdated),
                    AlertStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobAlertNotFound),
                    AlertStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    AlertStatus.FilterInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.JobAlertFiltersInvalid),
                    AlertStatus.NameTaken => (ErrorCodes.Conflict, JobPortalMessages.JobAlertNameTaken),
                    AlertStatus.LimitReached or AlertStatus.LeaseHeld => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobAlertFailed, userContext.UserId, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Pauses or resumes an alert of the seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: Pause and Resume on the Job Alerts page (A1, D6-4).
        /// Request Flow: JobAlertController.SetJobAlertPaused() -> JobAlertService.SetJobAlertPausedAsync() -> IJobAlertRepository.SetJobAlertPausedAsync().
        /// Validation Details: JobAlertPauseDTOValidator ran before the action (id above 0).
        /// Business Logic: A resume starts the alert again from now (no burst of the jobs published while paused) and clears a pause of the system.
        /// Response Details: Success with "Job alert paused." or "Job alert resumed."; NotFound; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The alert id and the pause flag.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetJobAlertPausedAsync(JobAlertPauseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SetJobAlertPausedAsync(input);
                (result.StatusCode, result.StatusMessage) = (AlertStatus)saved.Result switch
                {
                    AlertStatus.Done => (ErrorCodes.Success, input.IsPaused ? JobPortalMessages.JobAlertPaused : JobPortalMessages.JobAlertResumed),
                    AlertStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobAlertNotFound),
                    AlertStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    AlertStatus.FilterInvalid or AlertStatus.NameTaken or AlertStatus.LimitReached or AlertStatus.LeaseHeld => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobAlertFailed, userContext.UserId, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an alert of the seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete on the Job Alerts page, after the confirmation (A1).
        /// Request Flow: JobAlertController.DeleteJobAlert() -> JobAlertService.DeleteJobAlertAsync() -> IJobAlertRepository.DeleteJobAlertAsync().
        /// Business Logic: A hard delete: its notices, the jobs it sent and its types go with it in one transaction; an open run of it is waited for (D6-14).
        /// Response Details: Success with "Job alert deleted."; NotFound; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The alert id.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteJobAlertAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var deleted = await repository.DeleteJobAlertAsync(id);
                (result.StatusCode, result.StatusMessage) = (AlertStatus)deleted.Result switch
                {
                    AlertStatus.Done => (ErrorCodes.Success, JobPortalMessages.JobAlertDeleted),
                    AlertStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobAlertNotFound),
                    AlertStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    AlertStatus.FilterInvalid or AlertStatus.NameTaken or AlertStatus.LimitReached or AlertStatus.LeaseHeld => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobAlertFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
