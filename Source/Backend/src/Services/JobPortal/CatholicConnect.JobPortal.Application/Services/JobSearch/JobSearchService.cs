namespace CatholicConnect.JobPortal.Application.Services.JobSearch
{
    /// <summary>
    /// Find Jobs, the job page and the employer page of the signed-in Job Seeker (phase JP4, PHASE.md D4-1 to D4-4).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the seeker's job reads: every read goes through JobPortal.fn_VisibleJob in the procedure, so a job or an employer out of reach
    ///   answers NotFound with one text each (no way to tell a hidden job from an unknown one); serves the cover photo, the job-description file and the employer
    ///   logo of a visible job only, under a fixed download name (stored names never leave the API).
    /// </summary>
    public class JobSearchService(IJobSearchRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<JobSearchService> logger): IJobSearchService
    {
        #region GET Methods

        /// <summary>
        /// Returns the filter choices of Find Jobs.
        /// </summary>
        /// <remarks>
        /// Purpose: The filter panel of Find Jobs.
        /// Request Flow: JobSearchController.GetJobFilters() -> JobSearchService.GetJobFiltersAsync() -> IJobSearchRepository.GetJobFiltersAsync().
        /// Business Logic: The dioceses are only the live dioceses that have a job visible to the seeker.
        /// Response Details: Success with "Data retrieved successfully."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with a JobFiltersResult.</returns>
        public async Task<ResultArgs> GetJobFiltersAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetJobFiltersAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobSearchFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of Find Jobs.
        /// </summary>
        /// <remarks>
        /// Purpose: The job list of Find Jobs (D4-2).
        /// Request Flow: JobSearchController.FindJobs() -> JobSearchService.FindJobsAsync() -> IJobSearchRepository.FindJobsAsync().
        /// Validation Details: FindJobsQueryDTOValidator ran before the action (page size at most 50, search at most 100, sort 1 to 3, the filter choices).
        /// Business Logic: Searched, filtered, sorted and paged in SQL on the visible jobs only.
        /// Response Details: Success with "Data retrieved successfully." and the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, the filters, the paging and the sort.</param>
        /// <returns>ResultArgs with a PagedResult of JobCardResult.</returns>
        public async Task<ResultArgs> FindJobsAsync(FindJobsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.FindJobsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobSearchFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the job page of a visible job and records Recently Viewed.
        /// </summary>
        /// <remarks>
        /// Purpose: The job page (D4-3).
        /// Request Flow: JobSearchController.GetJobDetail() -> JobSearchService.GetJobDetailAsync() -> IJobSearchRepository.GetJobDetailAsync().
        /// Business Logic: A job that does not exist, is not Open, is deleted or is not in the seeker's audience answers NotFound; the audience, the click count and
        /// the creator are never answered. The view is recorded in the same procedure call.
        /// Response Details: Success with "Data retrieved successfully."; NotFound with "Job not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with a JobDetailResult, or NotFound.</returns>
        public async Task<ResultArgs> GetJobDetailAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var job = await repository.GetJobDetailAsync(id);
                (result.StatusCode, result.StatusMessage) = job is null ? (ErrorCodes.NotFound, JobPortalMessages.JobNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = job;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobSearchFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the cover photo of a visible job.
        /// </summary>
        /// <remarks>
        /// Purpose: The cover photo on the job card and the job page.
        /// Request Flow: JobSearchController.GetJobCover() -> JobSearchService.GetJobCoverAsync() -> IJobSearchRepository.GetJobFilesAsync(), IFileHandlerService.GetFileAsync().
        /// Business Logic: A job out of reach answers "Job not found."; a visible job without a cover (or a stored name missing on disk, logged) answers "File not
        /// found.". The content type follows the stored extension, which the poster's upload checked against the first bytes.
        /// Response Details: Success with a FileDownloadResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        public async Task<ResultArgs> GetJobCoverAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var files = await repository.GetJobFilesAsync(id);
                byte[]? content = files?.CoverFileName is null ? null : await fileHandler.GetFileAsync(JobPortalFilePaths.JobCoverFolder, files.CoverFileName);
                if (files?.CoverFileName is not null && content is null)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.JobFileMissing, files.CoverFileName, id);
                }

                string extension = Path.GetExtension(files?.CoverFileName ?? string.Empty).ToLowerInvariant();
                (result.StatusCode, result.StatusMessage) = files is null ? (ErrorCodes.NotFound, JobPortalMessages.JobNotFound)
                    : content is null ? (ErrorCodes.NotFound, JobPortalMessages.FileNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = content is null ? null : new FileDownloadResult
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
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobSearchFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the job-description file of a visible job.
        /// </summary>
        /// <remarks>
        /// Purpose: The job-description download on the job page.
        /// Request Flow: JobSearchController.GetJobDescriptionFile() -> JobSearchService.GetJobDescriptionFileAsync() -> IJobSearchRepository.GetJobFilesAsync(),
        /// IFileHandlerService.GetFileAsync().
        /// Business Logic: As the cover photo; served as a PDF under its stored title (the poster's file name, as on the poster's side), or
        /// JobPortalFilePaths.DescriptionDownloadName when it has none.
        /// Response Details: Success with a FileDownloadResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        public async Task<ResultArgs> GetJobDescriptionFileAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var files = await repository.GetJobFilesAsync(id);
                byte[]? content = files?.DescriptionFileName is null ? null : await fileHandler.GetFileAsync(JobPortalFilePaths.JobFileFolder, files.DescriptionFileName);
                if (files?.DescriptionFileName is not null && content is null)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.JobFileMissing, files.DescriptionFileName, id);
                }

                (result.StatusCode, result.StatusMessage) = files is null ? (ErrorCodes.NotFound, JobPortalMessages.JobNotFound)
                    : content is null ? (ErrorCodes.NotFound, JobPortalMessages.FileNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = content is null ? null : new FileDownloadResult
                {
                    Content = content,
                    ContentType = UploadLimits.PdfContentType,
                    FileName = string.IsNullOrWhiteSpace(files?.DescriptionFileTitle) ? JobPortalFilePaths.DescriptionDownloadName : files.DescriptionFileTitle
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobSearchFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns an employer that has a job the seeker may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The employer page (D4-4).
        /// Request Flow: JobSearchController.GetEmployer() -> JobSearchService.GetEmployerAsync() -> IJobSearchRepository.GetEmployerAsync().
        /// Validation Details: EmployerKeyDTOValidator ran before the action.
        /// Business Logic: Only while the unit has at least one job the seeker may see; otherwise NotFound (no directory of units).
        /// Response Details: Success with "Data retrieved successfully."; NotFound with "Employer not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The posting unit.</param>
        /// <returns>ResultArgs with an EmployerProfileResult, or NotFound.</returns>
        public async Task<ResultArgs> GetEmployerAsync(EmployerKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var employer = await repository.GetEmployerAsync(key);
                (result.StatusCode, result.StatusMessage) = employer is null ? (ErrorCodes.NotFound, JobPortalMessages.EmployerNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = employer;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobSearchFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the jobs of an employer the seeker may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The job list of the employer page (D4-4).
        /// Request Flow: JobSearchController.GetEmployerJobs() -> JobSearchService.GetEmployerJobsAsync() -> IJobSearchRepository.GetEmployerJobsAsync().
        /// Validation Details: EmployerJobsQueryDTOValidator ran before the action.
        /// Business Logic: Only the visible jobs, newest first; an employer out of reach has an empty page.
        /// Response Details: Success with "Data retrieved successfully." and the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The posting unit and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of JobCardResult.</returns>
        public async Task<ResultArgs> GetEmployerJobsAsync(EmployerJobsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetEmployerJobsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobSearchFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the logo of an employer that has a job the seeker may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The employer logo on the job page and the employer page.
        /// Request Flow: JobSearchController.GetEmployerLogo() -> JobSearchService.GetEmployerLogoAsync() -> IJobSearchRepository.GetEmployerLogoAsync(),
        /// IFileHandlerService.GetFileAsync().
        /// Validation Details: EmployerKeyDTOValidator ran before the action.
        /// Business Logic: An employer out of reach answers "Employer not found."; no logo (or a stored name missing on disk, logged) answers "File not found.".
        /// Response Details: Success with a FileDownloadResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The posting unit.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        public async Task<ResultArgs> GetEmployerLogoAsync(EmployerKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var logo = await repository.GetEmployerLogoAsync(key);
                byte[]? content = logo?.LogoFileName is null ? null : await fileHandler.GetFileAsync(JobPortalFilePaths.EmployerLogoFolder, logo.LogoFileName);
                if (logo?.LogoFileName is not null && content is null)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.EmployerUnitLogoMissing, logo.LogoFileName, key.UnitKind, key.UnitId);
                }

                string extension = Path.GetExtension(logo?.LogoFileName ?? string.Empty).ToLowerInvariant();
                (result.StatusCode, result.StatusMessage) = logo is null ? (ErrorCodes.NotFound, JobPortalMessages.EmployerNotFound)
                    : content is null ? (ErrorCodes.NotFound, JobPortalMessages.FileNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = content is null ? null : new FileDownloadResult
                {
                    Content = content,
                    FileName = JobPortalFilePaths.LogoDownloadName + extension,
                    ContentType = extension switch
                    {
                        UploadLimits.PngExtension => UploadLimits.PngContentType,
                        UploadLimits.WebpExtension => UploadLimits.WebpContentType,
                        _ => UploadLimits.JpegContentType
                    }
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobSearchFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of Jobs for You.
        /// </summary>
        /// <remarks>
        /// Purpose: Jobs for You (phase JP6, A4, D6-11).
        /// Request Flow: JobSearchController.GetJobsForYou() -> JobSearchService.GetJobsForYouAsync() -> IJobSearchRepository.GetJobsForYouAsync().
        /// Validation Details: SeekerPageQueryDTOValidator ran before the action (page size at most 50).
        /// Business Logic: Only visible jobs posted in the last 60 days that the seeker has not applied to, ranked by a simple score of the skills, the preferred
        /// employment and workplace types and the places (no machine learning); each row says why it is shown. A seeker with no skill and no preference gets an
        /// empty page with hasSignals false.
        /// Response Details: Success with "Data retrieved successfully." and { hasSignals, page }; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>ResultArgs with a JobsForYouResult.</returns>
        public async Task<ResultArgs> GetJobsForYouAsync(SeekerPageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetJobsForYouAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.JobSearchFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
