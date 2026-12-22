namespace CatholicConnect.JobPortal.Application.Services.Job
{
    /// <summary>
    /// The jobs of the poster's unit (phase JP1a, README section 3.4, decisions JP-D18, JP-D19, JP-D21).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the poster's job pages: cleans and sanitises the job before it is stored (rich text through ConversionHelper.ToSafeRichText),
    ///   maps the procedure outcomes (JobManageStatus) to catalog messages and status codes, and stores, copies, serves and removes the cover photos and
    ///   job-description files under the service file root with server-chosen names.
    /// - The account is the token's (UserContextData.UserId); the procedure derives the poster's unit from it and scopes every action to that unit, so a job of
    ///   another unit answers "Job not found.".
    /// </summary>
    public class JobService(IJobRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<JobService> logger): IJobService
    {
        #region GET Methods

        /// <summary>
        /// Returns the options of the job form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Hiring For, Category, Employment Type, Workplace Type and level lists of Add / Edit Job.
        /// Request Flow: JobController.GetJobOptions() -> JobService.GetJobOptionsAsync() -> IJobRepository.GetJobOptionsAsync().
        /// Business Logic: No hiring unit means the account is not a current Poster: Forbidden.
        /// Response Details: Success with "Data retrieved successfully." and a JobOptionsResult; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with a JobOptionsResult, or Forbidden.</returns>
        public async Task<ResultArgs> GetJobOptionsAsync()
        {
            var result = new ResultArgs();
            try
            {
                var options = await repository.GetJobOptionsAsync();
                (result.StatusCode, result.StatusMessage) = options.HiringUnits.Count == 0 ? (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = options.HiringUnits.Count == 0 ? null : options;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobListReadFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of My Jobs.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Jobs table (server-bound, F-14).
        /// Request Flow: JobController.GetMyJobs() -> JobService.GetMyJobsAsync() -> IJobRepository.GetMyJobsAsync().
        /// Validation Details: JobQueryDTOValidator ran before the action.
        /// Business Logic: The jobs are those of the poster's unit; the state is read from the status and dates by the procedure.
        /// Response Details: Success with "Data retrieved successfully." and a PagedResult of JobListResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and state filter.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetMyJobsAsync(JobQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetMyJobsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobListReadFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Job and Job Details.
        /// Request Flow: JobController.GetJob() -> JobService.GetJobAsync() -> IJobRepository.GetJobAsync().
        /// Business Logic: A job of another unit, a deleted job or an unknown id answers NotFound; the stored file names are never sent.
        /// Response Details: Success with "Data retrieved successfully." and the JobResult; NotFound with "Job not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with the JobResult, or NotFound.</returns>
        public async Task<ResultArgs> GetJobAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var job = await repository.GetJobAsync(id);
                (result.StatusCode, result.StatusMessage) = job is null ? (ErrorCodes.NotFound, JobPortalMessages.JobNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = job;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobReadFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the cover photo of a job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The cover on My Jobs, Edit Job and the preview.
        /// Request Flow: JobController.GetJobCover() -> JobService.GetJobCoverAsync() -> IJobRepository.GetJobAsync() and IFileHandlerService.GetFileAsync().
        /// Business Logic: Only a job of the poster's unit (JP4 adds the seeker's visibility check); the content type follows the stored extension, which the
        /// upload checked against the file's first bytes. A row naming a file missing on disk is logged.
        /// Response Details: Success with a FileDownloadResult; NotFound with "File not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        public async Task<ResultArgs> GetJobCoverAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var job = await repository.GetJobAsync(id);
                byte[]? content = job?.CoverFileName is null ? null : await fileHandler.GetFileAsync(JobPortalFilePaths.JobCoverFolder, job.CoverFileName);
                if (job?.CoverFileName is not null && content is null)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.JobFileMissing, job.CoverFileName, id);
                }

                if (job?.CoverFileName is null || content is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = JobPortalMessages.FileNotFound;
                }
                else
                {
                    string extension = Path.GetExtension(job.CoverFileName).ToLowerInvariant();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new FileDownloadResult
                    {
                        Content = content,
                        FileName = JobPortalFilePaths.CoverDownloadName + extension,
                        ContentType = extension switch
                        {
                            UploadLimits.PngExtension => UploadLimits.PngContentType,
                            UploadLimits.WebpExtension => UploadLimits.WebpContentType,
                            _ => UploadLimits.JpegContentType
                        }
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobReadFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the job-description file of a job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Download the job description from Edit Job and Job Details.
        /// Request Flow: JobController.GetJobFile() -> JobService.GetJobFileAsync() -> IJobRepository.GetJobAsync() and IFileHandlerService.GetFileAsync().
        /// Business Logic: Only a job of the poster's unit (JP4 adds the seeker's visibility check); served as a PDF under the poster's file name.
        /// Response Details: Success with a FileDownloadResult; NotFound with "File not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        public async Task<ResultArgs> GetJobFileAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var job = await repository.GetJobAsync(id);
                byte[]? content = job?.DescriptionFileName is null ? null : await fileHandler.GetFileAsync(JobPortalFilePaths.JobFileFolder, job.DescriptionFileName);
                if (job?.DescriptionFileName is not null && content is null)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.JobFileMissing, job.DescriptionFileName, id);
                }

                if (job?.DescriptionFileName is null || content is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = JobPortalMessages.FileNotFound;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = UploadLimits.PdfContentType, FileName = job.DescriptionFileTitle ?? JobPortalFilePaths.DescriptionDownloadName };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobReadFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the application form of a job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The Application Form step of Add / Edit Job (phase JP1b).
        /// Request Flow: JobController.GetJobForm() -> JobService.GetJobFormAsync() -> IJobRepository.GetJobFormAsync().
        /// Business Logic: A job of another unit, a deleted job or an unknown id answers NotFound; IsLocked tells the page which questions may still change.
        /// Response Details: Success with "Data retrieved successfully." and the JobFormResult; NotFound with "Job not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with the JobFormResult, or NotFound.</returns>
        public async Task<ResultArgs> GetJobFormAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var form = await repository.GetJobFormAsync(id);
                (result.StatusCode, result.StatusMessage) = form is null ? (ErrorCodes.NotFound, JobPortalMessages.JobNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = form;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobFormFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the audience of a job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The Who Can See This Job step of Add / Edit Job (phase JP2).
        /// Request Flow: JobController.GetJobAudience() -> JobService.GetJobAudienceAsync() -> IJobRepository.GetJobAudienceAsync().
        /// Business Logic: A job of another unit, a deleted job or an unknown id answers NotFound; Everyone is one place { 0, 0, "Everyone" } and no audience is an
        /// empty list; AnyPlace is false for a Parish Poster, who chooses only its own parish and diocese (a School Poster: also its school).
        /// Response Details: Success with "Data retrieved successfully." and the JobAudienceResult; NotFound with "Job not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with the JobAudienceResult, or NotFound.</returns>
        public async Task<ResultArgs> GetJobAudienceAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var audience = await repository.GetJobAudienceAsync(id);
                (result.StatusCode, result.StatusMessage) = audience is null ? (ErrorCodes.NotFound, JobPortalMessages.JobNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = audience;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobAudienceFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the places the poster may choose for an audience.
        /// </summary>
        /// <remarks>
        /// Purpose: The place picker of the Who Can See This Job step (server-bound, F-14; phase JP2).
        /// Request Flow: JobController.GetAudiencePlaces() -> JobService.GetAudiencePlacesAsync() -> IJobRepository.GetAudiencePlacesAsync().
        /// Validation Details: AudiencePlaceQueryDTOValidator ran before the action.
        /// Business Logic: Live dioceses, the parishes or the schools, optionally of one diocese, by name prefix, sorted by name
        /// then id; a Parish Poster gets only its own diocese and parish (a School Poster: also its school).
        /// Response Details: Success with "Data retrieved successfully." and a PagedResult of AudiencePlaceResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind of place, the optional diocese, the paging and the search.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetAudiencePlacesAsync(AudiencePlaceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetAudiencePlacesAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.AudiencePlacesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the groups of one kind the poster may choose for an audience.
        /// </summary>
        /// <remarks>
        /// Purpose: The group picker of the Who section of the Who Can See It step (server-bound, F-14; phase JP8 D8-6).
        /// Request Flow: JobController.GetAudienceGroups() -> JobService.GetAudienceGroupsAsync() -> IJobRepository.GetAudienceGroupsAsync().
        /// Validation Details: AudienceGroupQueryDTOValidator ran before the action.
        /// Business Logic: The live, active ministry bodies or congregations (with an active presence) of the dioceses the poster may target, optionally of one
        /// diocese, by name prefix (a congregation also by its abbreviation), sorted by name then id; a Parish Poster gets those of its own diocese only. A role
        /// kind, an inactive or an unknown kind is refused (-6). No count of members is ever answered (D8-10).
        /// Response Details: Success with "Data retrieved successfully." and a PagedResult of AudienceGroupResult; Forbidden (-2, not a Poster); UnprocessableEntity
        /// "Some groups cannot be chosen for this job." (-6); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind of group, the optional diocese, the paging and the search.</param>
        /// <returns>ResultArgs with the page, or the refusal.</returns>
        public async Task<ResultArgs> GetAudienceGroupsAsync(AudienceGroupQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetAudienceGroupsAsync(query);
                (result.StatusCode, result.StatusMessage) = (JobManageStatus)read.Result switch
                {
                    JobManageStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.AudienceGroupInvalid),
                    JobManageStatus.NotFound or JobManageStatus.HiringNotAllowed or JobManageStatus.WrongState or JobManageStatus.ClosingDatePassed or JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = read.Result == (int)JobManageStatus.Done ? read.Page : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.AudienceGroupsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new Draft, or changes a job when the input is a JobUpdateDTO.
        /// </summary>
        /// <remarks>
        /// Purpose: Save as Draft and Save Changes of Add / Edit Job.
        /// Request Flow: JobController.SaveJob() or UpdateJob() -> JobService.SaveJobAsync() -> IJobRepository.SaveJobAsync().
        /// Validation Details: JobDTOValidator or JobUpdateDTOValidator ran before the action; About the Role is checked again after sanitising.
        /// Business Logic: Text fields are trimmed (empty optional text becomes null), the rich text parts are sanitised (an optional part with no text becomes
        /// null), the currency defaults to USD, the languages and requirements are trimmed; the skill ids are passed as sent. The procedure checks the poster, the
        /// hiring unit, the lookups and the skill ids (a listed skill, or on an edit one the job already has); a closed job cannot be changed.
        /// Response Details: Created with "Saved successfully." and the new id; Success with "Updated successfully."; BadRequest (About the Role empty after
        /// sanitising); Forbidden; NotFound; Conflict (closed); UnprocessableEntity (hiring unit, lookup or skill id); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The job fields; a JobUpdateDTO names the job to change.</param>
        /// <returns>ResultArgs with the new id or Success, or the refusal.</returns>
        public async Task<ResultArgs> SaveJobAsync(JobDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            int jobId = (input as JobUpdateDTO)?.Id ?? 0;
            try
            {
                input.Title = input.Title?.Trim();
                input.Location = input.Location?.Trim();
                input.CuriaOffice = string.IsNullOrWhiteSpace(input.CuriaOffice) ? null : input.CuriaOffice.Trim();
                input.ContactName = string.IsNullOrWhiteSpace(input.ContactName) ? null : input.ContactName.Trim();
                input.ContactEmail = string.IsNullOrWhiteSpace(input.ContactEmail) ? null : input.ContactEmail.Trim();
                input.ContactPhone = string.IsNullOrWhiteSpace(input.ContactPhone) ? null : input.ContactPhone.Trim();
                input.ApplyUrl = string.IsNullOrWhiteSpace(input.ApplyUrl) ? null : input.ApplyUrl.Trim();
                input.CurrencyCode = string.IsNullOrWhiteSpace(input.CurrencyCode) ? JobLimits.DefaultCurrency : input.CurrencyCode.Trim();
                input.AboutRole = ConversionHelper.ToSafeRichText(input.AboutRole);
                input.Responsibilities = ConversionHelper.RichTextHasText(input.Responsibilities) ? ConversionHelper.ToSafeRichText(input.Responsibilities) : null;
                input.RequiredQualifications = ConversionHelper.RichTextHasText(input.RequiredQualifications) ? ConversionHelper.ToSafeRichText(input.RequiredQualifications) : null;
                input.PreferredQualifications = ConversionHelper.RichTextHasText(input.PreferredQualifications) ? ConversionHelper.ToSafeRichText(input.PreferredQualifications) : null;
                input.Benefits = ConversionHelper.RichTextHasText(input.Benefits) ? ConversionHelper.ToSafeRichText(input.Benefits) : null;
                input.Languages = [.. input.Languages.Select(language => language.Trim()).Where(language => language.Length > 0)];
                input.Requirements = [.. input.Requirements.Select(requirement => requirement.Trim()).Where(requirement => requirement.Length > 0)];
                if (!ConversionHelper.RichTextHasText(input.AboutRole))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = JobPortalMessages.AboutRoleRequired;
                }
                else
                {
                    var saved = await repository.SaveJobAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (jobId > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.Created, ErrorMessages.SavedSuccessfully)) : (JobManageStatus)saved.Result switch
                    {
                        JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                        JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                        JobManageStatus.HiringNotAllowed => (ErrorCodes.UnprocessableEntity, JobPortalMessages.HiringUnitNotAllowed),
                        JobManageStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.LookupInvalid),
                        JobManageStatus.WrongState => (ErrorCodes.Conflict, JobPortalMessages.JobNotEditable),
                        JobManageStatus.ClosingDatePassed => (ErrorCodes.UnprocessableEntity, JobPortalMessages.ClosingDatePassed),
                        JobManageStatus.Done or JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? (jobId > 0 ? jobId : saved.Result) : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobWriteFailed, jobId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                result.ResultData = null;
            }

            return result;
        }

        /// <summary>
        /// Publishes a Draft now or on a later moment, or re-schedules a Scheduled job.
        /// </summary>
        /// <remarks>
        /// Purpose: Publish and Schedule of the preview step and My Jobs.
        /// Request Flow: JobController.PublishJob() -> JobService.PublishJobAsync() -> IJobRepository.PublishJobAsync().
        /// Validation Details: JobPublishDTOValidator ran before the action.
        /// Business Logic: A moment in the future schedules the job; none or a past one publishes it now. The procedure refuses a job that is not a Draft or
        /// Scheduled, a closing date that has passed or comes before the publish date, and a job without an audience (phase JP2).
        /// Response Details: Success with "Published successfully." or "Scheduled successfully."; Forbidden; NotFound; Conflict; UnprocessableEntity (closing date, a hiring unit no longer allowed, an inactive category, no audience, a place of the audience no longer allowed, a group of the audience no longer allowed (phase JP8, -11));
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The job and the publish moment.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> PublishJobAsync(JobPublishDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.PublishJobAsync(input);
                bool scheduled = input.PublishAt is not null && ConversionHelper.ToUtc(input.PublishAt.Value) > DateTime.UtcNow;
                (result.StatusCode, result.StatusMessage) = (JobManageStatus)saved.Result switch
                {
                    JobManageStatus.Done => (ErrorCodes.Success, scheduled ? JobPortalMessages.JobScheduled : JobPortalMessages.JobPublished),
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.WrongState => (ErrorCodes.Conflict, JobPortalMessages.JobNotPublishable),
                    JobManageStatus.ClosingDatePassed => (ErrorCodes.UnprocessableEntity, JobPortalMessages.ClosingDatePassed),
                    JobManageStatus.HiringNotAllowed => (ErrorCodes.UnprocessableEntity, JobPortalMessages.HiringUnitNotAllowed),
                    JobManageStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.LookupInvalid),
                    JobManageStatus.AudienceMissing => (ErrorCodes.UnprocessableEntity, JobPortalMessages.AudienceMissing),
                    JobManageStatus.AudienceNotAllowed => (ErrorCodes.UnprocessableEntity, JobPortalMessages.AudienceNotAllowed),
                    JobManageStatus.AudienceGroupNotAllowed => (ErrorCodes.UnprocessableEntity, JobPortalMessages.AudienceGroupNotAllowed),
                    JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)JobManageStatus.Done ? input.Id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobWriteFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Closes a Scheduled or Open job.
        /// </summary>
        /// <remarks>
        /// Purpose: Close of My Jobs and Job Details.
        /// Request Flow: JobController.CloseJob() -> JobService.CloseJobAsync() -> IJobRepository.CloseJobAsync().
        /// Validation Details: JobIdDTOValidator ran before the action.
        /// Business Logic: A Draft or an already closed job answers Conflict.
        /// Response Details: Success with "Closed successfully."; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The job.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> CloseJobAsync(JobIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.CloseJobAsync(input.Id);
                (result.StatusCode, result.StatusMessage) = (JobManageStatus)saved.Result switch
                {
                    JobManageStatus.Done => (ErrorCodes.Success, JobPortalMessages.JobClosed),
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.WrongState => (ErrorCodes.Conflict, JobPortalMessages.JobNotClosable),
                    JobManageStatus.HiringNotAllowed or JobManageStatus.ClosingDatePassed or JobManageStatus.LookupInvalid or JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)JobManageStatus.Done ? input.Id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobWriteFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Reopens a Closed job with a new closing date.
        /// </summary>
        /// <remarks>
        /// Purpose: Reopen of My Jobs and Job Details.
        /// Request Flow: JobController.ReopenJob() -> JobService.ReopenJobAsync() -> IJobRepository.ReopenJobAsync().
        /// Validation Details: JobReopenDTOValidator ran before the action.
        /// Business Logic: Only a job closed by hand or by its closing date; the new closing date must not have passed; the job must have an audience (phase JP2).
        /// Response Details: Success with "Reopened successfully."; Forbidden; NotFound; Conflict; UnprocessableEntity (closing date, a hiring unit no longer allowed, an inactive category, no audience, a place or (phase JP8, -11) a group of the audience no longer allowed); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The job and the new closing date.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> ReopenJobAsync(JobReopenDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.ReopenJobAsync(input);
                (result.StatusCode, result.StatusMessage) = (JobManageStatus)saved.Result switch
                {
                    JobManageStatus.Done => (ErrorCodes.Success, JobPortalMessages.JobReopened),
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.WrongState => (ErrorCodes.Conflict, JobPortalMessages.JobNotReopenable),
                    JobManageStatus.ClosingDatePassed => (ErrorCodes.UnprocessableEntity, JobPortalMessages.ClosingDatePassed),
                    JobManageStatus.HiringNotAllowed => (ErrorCodes.UnprocessableEntity, JobPortalMessages.HiringUnitNotAllowed),
                    JobManageStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.LookupInvalid),
                    JobManageStatus.AudienceMissing => (ErrorCodes.UnprocessableEntity, JobPortalMessages.AudienceMissing),
                    JobManageStatus.AudienceNotAllowed => (ErrorCodes.UnprocessableEntity, JobPortalMessages.AudienceNotAllowed),
                    JobManageStatus.AudienceGroupNotAllowed => (ErrorCodes.UnprocessableEntity, JobPortalMessages.AudienceGroupNotAllowed),
                    JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)JobManageStatus.Done ? input.Id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobWriteFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Duplicates a job as a new Draft, with copies of its files.
        /// </summary>
        /// <remarks>
        /// Purpose: Duplicate of My Jobs (post the same job again).
        /// Request Flow: JobController.DuplicateJob() -> JobService.DuplicateJobAsync() -> IJobRepository.DuplicateJobAsync(), IFileHandlerService.GetFileAsync() and
        /// SaveUniqueFileAsync(), IJobRepository.SetJobFileAsync().
        /// Validation Details: JobIdDTOValidator ran before the action.
        /// Business Logic: The procedure copies the job and its lists as a Draft; each file of the source is copied under a new name and recorded on the copy, so
        /// removing a file of one job never touches the other. A source file missing on disk is logged and skipped; a file whose copy fails is logged and its new file removed, the copy stays without it.
        /// Response Details: Created with "Duplicated successfully. The copy is a draft." and the new id; Forbidden; NotFound; UnprocessableEntity (a hiring unit no longer allowed, an inactive category); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The job.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        public async Task<ResultArgs> DuplicateJobAsync(JobIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var copy = await repository.DuplicateJobAsync(input.Id);
                byte[]? cover = copy.Result > 0 && copy.CoverFileName is not null ? await fileHandler.GetFileAsync(JobPortalFilePaths.JobCoverFolder, copy.CoverFileName) : null;
                byte[]? description = copy.Result > 0 && copy.DescriptionFileName is not null ? await fileHandler.GetFileAsync(JobPortalFilePaths.JobFileFolder, copy.DescriptionFileName) : null;
                string? coverCopy = null;
                if (cover is not null)
                {
                    try
                    {
                        using var stream = new MemoryStream(cover);
                        coverCopy = Path.GetFileName(await fileHandler.SaveUniqueFileAsync(stream, JobPortalFilePaths.JobCoverFolder, null, Path.GetExtension(copy.CoverFileName!)));
                        var stored = await repository.SetJobFileAsync(new JobStoredFileDTO { JobId = copy.Result, IsCover = true, FileName = coverCopy });
                        if (stored.Result != (int)JobManageStatus.Done)
                        {
                            fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.JobCoverFolder, coverCopy));
                        }
                    }
                    catch (Exception ex)
                    {
                        if (coverCopy is not null)
                        {
                            fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.JobCoverFolder, coverCopy));
                        }

                        AppLogger.LogWarning(logger, ex, JobPortalLogMessages.JobFileCopyFailed, copy.CoverFileName, copy.Result);
                    }
                }
                else if (copy.Result > 0 && copy.CoverFileName is not null)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.JobFileMissing, copy.CoverFileName, input.Id);
                }

                string? descriptionCopy = null;
                if (description is not null)
                {
                    try
                    {
                        using var stream = new MemoryStream(description);
                        descriptionCopy = Path.GetFileName(await fileHandler.SaveUniqueFileAsync(stream, JobPortalFilePaths.JobFileFolder, null, UploadLimits.PdfExtension));
                        var stored = await repository.SetJobFileAsync(new JobStoredFileDTO { JobId = copy.Result, IsCover = false, FileName = descriptionCopy, FileTitle = copy.DescriptionFileTitle });
                        if (stored.Result != (int)JobManageStatus.Done)
                        {
                            fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.JobFileFolder, descriptionCopy));
                        }
                    }
                    catch (Exception ex)
                    {
                        if (descriptionCopy is not null)
                        {
                            fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.JobFileFolder, descriptionCopy));
                        }

                        AppLogger.LogWarning(logger, ex, JobPortalLogMessages.JobFileCopyFailed, copy.DescriptionFileName, copy.Result);
                    }
                }
                else if (copy.Result > 0 && copy.DescriptionFileName is not null)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.JobFileMissing, copy.DescriptionFileName, input.Id);
                }

                (result.StatusCode, result.StatusMessage) = copy.Result > 0 ? (ErrorCodes.Created, JobPortalMessages.JobDuplicated) : (JobManageStatus)copy.Result switch
                {
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.HiringNotAllowed => (ErrorCodes.UnprocessableEntity, JobPortalMessages.HiringUnitNotAllowed),
                    JobManageStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.LookupInvalid),
                    JobManageStatus.Done or JobManageStatus.WrongState or JobManageStatus.ClosingDatePassed or JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = copy.Result > 0 ? copy.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobWriteFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                result.ResultData = null;
            }

            return result;
        }

        /// <summary>
        /// Stores the cover photo of a job, replacing the one it had.
        /// </summary>
        /// <remarks>
        /// Purpose: The cover photo of the Basics step (JP-D18).
        /// Request Flow: JobController.SaveJobCover() -> JobService.SaveJobCoverAsync() -> IFileHandlerService.SaveFileAsAsync(), IJobRepository.SetJobFileAsync(),
        /// IFileHandlerService.DeleteFile().
        /// Validation Details: JobCoverDTOValidator ran before the action (JPEG, PNG or WebP by the first bytes and the extension, at most 2 MB).
        /// Business Logic: The file is stored first under a server-chosen name, then recorded; when the procedure refuses or fails, the new file is removed. After
        /// the record, the file it replaced is removed.
        /// Response Details: Success with "Updated successfully."; Forbidden; NotFound; Conflict for a Closed job; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The job and the image.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SaveJobCoverAsync(JobCoverDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(input.File);
            var result = new ResultArgs();
            string fileName = $"{Guid.NewGuid():N}{Path.GetExtension(input.File.FileName).ToLowerInvariant()}";
            string path = Path.Combine(JobPortalFilePaths.JobCoverFolder, fileName);
            try
            {
                await fileHandler.SaveFileAsAsync(input.File, JobPortalFilePaths.JobCoverFolder, fileName);
                JobManageResult saved;
                try
                {
                    saved = await repository.SetJobFileAsync(new JobStoredFileDTO { JobId = input.JobId, IsCover = true, FileName = fileName });
                }
                catch (Exception)
                {
                    fileHandler.DeleteFile(path);
                    throw;
                }

                if (saved.Result != (int)JobManageStatus.Done)
                {
                    fileHandler.DeleteFile(path);
                }
                else if (saved.OldFileName is not null)
                {
                    fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.JobCoverFolder, saved.OldFileName));
                }

                (result.StatusCode, result.StatusMessage) = (JobManageStatus)saved.Result switch
                {
                    JobManageStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.WrongState => (ErrorCodes.Conflict, JobPortalMessages.JobNotEditable),
                    JobManageStatus.HiringNotAllowed or JobManageStatus.ClosingDatePassed or JobManageStatus.LookupInvalid or JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)JobManageStatus.Done ? input.JobId : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobWriteFailed, input.JobId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the job-description file of a job, replacing the one it had.
        /// </summary>
        /// <remarks>
        /// Purpose: The optional job-description PDF of the Description step (JP-D18).
        /// Request Flow: JobController.SaveJobFile() -> JobService.SaveJobFileAsync() -> IFileHandlerService.SaveFileAsAsync(), IJobRepository.SetJobFileAsync(),
        /// IFileHandlerService.DeleteFile().
        /// Validation Details: JobDescriptionFileDTOValidator ran before the action (PDF by the first bytes and the extension, at most 5 MB, name at most 150).
        /// Business Logic: As SaveJobCoverAsync; the poster's file name (without any folder part) is kept as the download name.
        /// Response Details: Success with "Updated successfully."; Forbidden; NotFound; Conflict for a Closed job; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The job and the PDF.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SaveJobFileAsync(JobDescriptionFileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(input.File);
            var result = new ResultArgs();
            string fileName = $"{Guid.NewGuid():N}{UploadLimits.PdfExtension}";
            string path = Path.Combine(JobPortalFilePaths.JobFileFolder, fileName);
            try
            {
                await fileHandler.SaveFileAsAsync(input.File, JobPortalFilePaths.JobFileFolder, fileName);
                JobManageResult saved;
                try
                {
                    saved = await repository.SetJobFileAsync(new JobStoredFileDTO { JobId = input.JobId, IsCover = false, FileName = fileName, FileTitle = Path.GetFileName(input.File.FileName) });
                }
                catch (Exception)
                {
                    fileHandler.DeleteFile(path);
                    throw;
                }

                if (saved.Result != (int)JobManageStatus.Done)
                {
                    fileHandler.DeleteFile(path);
                }
                else if (saved.OldFileName is not null)
                {
                    fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.JobFileFolder, saved.OldFileName));
                }

                (result.StatusCode, result.StatusMessage) = (JobManageStatus)saved.Result switch
                {
                    JobManageStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.WrongState => (ErrorCodes.Conflict, JobPortalMessages.JobNotEditable),
                    JobManageStatus.HiringNotAllowed or JobManageStatus.ClosingDatePassed or JobManageStatus.LookupInvalid or JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)JobManageStatus.Done ? input.JobId : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobWriteFailed, input.JobId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the application form of a job, replacing its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the Application Form step of Add / Edit Job (phase JP1b).
        /// Request Flow: JobController.SaveJobForm() -> JobService.SaveJobFormAsync() -> IJobRepository.SaveJobFormAsync().
        /// Business Logic: The procedure checks every rule again (kinds, texts, options, ids of the job) and trims the texts; a Closed job is refused, and a form
        /// that has received an application (FormLockedAt) takes only its unchanged questions and new optional ones.
        /// Response Details: Success with "Updated successfully."; Forbidden; NotFound; Conflict for a Closed job or a locked form; UnprocessableEntity for an
        /// invalid form; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The job and its questions.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SaveJobFormAsync(JobFormDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveJobFormAsync(input);
                (result.StatusCode, result.StatusMessage) = (JobManageStatus)saved.Result switch
                {
                    JobManageStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.WrongState => (ErrorCodes.Conflict, JobPortalMessages.JobNotEditable),
                    JobManageStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.FormInvalid),
                    JobManageStatus.FormLocked => (ErrorCodes.Conflict, JobPortalMessages.FormLocked),
                    JobManageStatus.HiringNotAllowed or JobManageStatus.ClosingDatePassed or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)JobManageStatus.Done ? input.JobId : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobFormFailed, input.JobId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the audience of a job, replacing its places and storing OpenToMovers.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the Who Can See This Job step of Add / Edit Job (phase JP2).
        /// Request Flow: JobController.SaveJobAudience() -> JobService.SaveJobAudienceAsync() -> IJobRepository.SaveJobAudienceAsync().
        /// Validation Details: JobAudienceDTOValidator ran before the action.
        /// Business Logic: The procedure checks every rule again (Everyone alone, at most 50 places, each once, each a live diocese, parish or school, and only its
        /// own places for a Parish Poster); an empty list removes the audience, after which the job cannot be published or reopened. The groups (phase JP8): at
        /// most 20, each once, each one the poster may choose now (-11 otherwise); an empty group list removes the limit. A Closed job is refused; a change of an
        /// Open job (places, groups or the flag) is logged in JobPortal.JobAudienceHistory. Nothing is logged with a group or person name. A version that is not
        /// the job's current one is refused (-12, Conflict "Who can see this job was changed by someone else. Reload, then try again.", script 778); only a
        /// group the poster adds must pass the rule, a stored group kept may stay (publish and reopen still refuse it).
        /// Response Details: Success with "Updated successfully."; Forbidden; NotFound; Conflict for a Closed job; UnprocessableEntity for an invalid place
        /// ("Choose a diocese, parish or school from the list.") or a group that cannot be chosen ("Some groups cannot be chosen for this job."); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The job, the flag, its places and its groups.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SaveJobAudienceAsync(JobAudienceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveJobAudienceAsync(input);
                (result.StatusCode, result.StatusMessage) = (JobManageStatus)saved.Result switch
                {
                    JobManageStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.WrongState => (ErrorCodes.Conflict, JobPortalMessages.JobNotEditable),
                    JobManageStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.AudienceInvalid),
                    JobManageStatus.AudienceGroupNotAllowed => (ErrorCodes.UnprocessableEntity, JobPortalMessages.AudienceGroupInvalid),
                    JobManageStatus.AudienceChanged => (ErrorCodes.Conflict, JobPortalMessages.AudienceChanged),
                    JobManageStatus.HiringNotAllowed or JobManageStatus.ClosingDatePassed or JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)JobManageStatus.Done ? input.JobId : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobAudienceFailed, input.JobId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a Draft and its files.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of a Draft on My Jobs.
        /// Request Flow: JobController.DeleteJob() -> JobService.DeleteJobAsync() -> IJobRepository.DeleteJobAsync(), IFileHandlerService.DeleteFile().
        /// Business Logic: Only a Draft (a published job is closed instead, so its history stays); the row is soft-deleted and its files removed.
        /// Response Details: Success with "Deleted successfully."; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> DeleteJobAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var deleted = await repository.DeleteJobAsync(id);
                if (deleted.Result == (int)JobManageStatus.Done && deleted.CoverFileName is not null)
                {
                    fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.JobCoverFolder, deleted.CoverFileName));
                }

                if (deleted.Result == (int)JobManageStatus.Done && deleted.DescriptionFileName is not null)
                {
                    fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.JobFileFolder, deleted.DescriptionFileName));
                }

                (result.StatusCode, result.StatusMessage) = (JobManageStatus)deleted.Result switch
                {
                    JobManageStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.WrongState => (ErrorCodes.Conflict, JobPortalMessages.JobNotDeletable),
                    JobManageStatus.HiringNotAllowed or JobManageStatus.ClosingDatePassed or JobManageStatus.LookupInvalid or JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                };
                result.ResultData = deleted.Result == (int)JobManageStatus.Done ? id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobWriteFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the cover photo of a job.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove Photo of the Basics step.
        /// Request Flow: JobController.DeleteJobCover() -> JobService.DeleteJobCoverAsync() -> IJobRepository.SetJobFileAsync(), IFileHandlerService.DeleteFile().
        /// Business Logic: The record is cleared first, then the file removed; a job with no cover answers NotFound.
        /// Response Details: Success with "Removed successfully."; Forbidden; NotFound; Conflict for a Closed job; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> DeleteJobCoverAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var removed = await repository.SetJobFileAsync(new JobStoredFileDTO { JobId = id, IsCover = true });
                if (removed.Result == (int)JobManageStatus.Done && removed.OldFileName is not null)
                {
                    fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.JobCoverFolder, removed.OldFileName));
                }

                (result.StatusCode, result.StatusMessage) = (JobManageStatus)removed.Result switch
                {
                    JobManageStatus.Done when removed.OldFileName is not null => (ErrorCodes.Success, JobPortalMessages.FileRemoved),
                    JobManageStatus.Done => (ErrorCodes.NotFound, JobPortalMessages.FileNotFound),
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.WrongState => (ErrorCodes.Conflict, JobPortalMessages.JobNotEditable),
                    JobManageStatus.HiringNotAllowed or JobManageStatus.ClosingDatePassed or JobManageStatus.LookupInvalid or JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                };
                result.ResultData = result.StatusCode == ErrorCodes.Success ? id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobWriteFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the job-description file of a job.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove File of the Description step.
        /// Request Flow: JobController.DeleteJobFile() -> JobService.DeleteJobFileAsync() -> IJobRepository.SetJobFileAsync(), IFileHandlerService.DeleteFile().
        /// Business Logic: The record is cleared first, then the file removed; a job with no file answers NotFound.
        /// Response Details: Success with "Removed successfully."; Forbidden; NotFound; Conflict for a Closed job; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> DeleteJobFileAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var removed = await repository.SetJobFileAsync(new JobStoredFileDTO { JobId = id, IsCover = false });
                if (removed.Result == (int)JobManageStatus.Done && removed.OldFileName is not null)
                {
                    fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.JobFileFolder, removed.OldFileName));
                }

                (result.StatusCode, result.StatusMessage) = (JobManageStatus)removed.Result switch
                {
                    JobManageStatus.Done when removed.OldFileName is not null => (ErrorCodes.Success, JobPortalMessages.FileRemoved),
                    JobManageStatus.Done => (ErrorCodes.NotFound, JobPortalMessages.FileNotFound),
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.WrongState => (ErrorCodes.Conflict, JobPortalMessages.JobNotEditable),
                    JobManageStatus.HiringNotAllowed or JobManageStatus.ClosingDatePassed or JobManageStatus.LookupInvalid or JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                };
                result.ResultData = result.StatusCode == ErrorCodes.Success ? id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobWriteFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
