namespace CatholicConnect.JobPortal.Application.Services.Employer
{
    /// <summary>
    /// The employer profile of the poster's unit (phase JP1a, README section 3.3).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the Employer Profile page: sanitises the about text, maps the procedure outcomes to catalog messages and stores, serves and
    ///   removes the logo under the service file root with a server-chosen name. The unit is the one of the token's account, derived by the procedure.
    /// </summary>
    public class EmployerService(IEmployerRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<EmployerService> logger): IEmployerService
    {
        #region GET Methods

        /// <summary>
        /// Returns the employer profile of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The Employer Profile page.
        /// Request Flow: EmployerController.GetEmployer() -> EmployerService.GetEmployerAsync() -> IEmployerRepository.GetEmployerAsync().
        /// Business Logic: The procedure answers a row for a current Poster even before the first save; no row means the account is not a current Poster.
        /// Response Details: Success with "Data retrieved successfully." and the EmployerResult; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the EmployerResult, or Forbidden.</returns>
        public async Task<ResultArgs> GetEmployerAsync()
        {
            var result = new ResultArgs();
            try
            {
                var employer = await repository.GetEmployerAsync();
                (result.StatusCode, result.StatusMessage) = employer is null ? (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = employer;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.EmployerFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the logo of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo on the Employer Profile page, and on a job with no cover photo (JP-D21).
        /// Request Flow: EmployerController.GetEmployerLogo() -> EmployerService.GetEmployerLogoAsync() -> IEmployerRepository.GetEmployerAsync() and
        /// IFileHandlerService.GetFileAsync().
        /// Business Logic: The content type follows the stored extension, which the upload checked against the file's first bytes; a row naming a missing file is logged.
        /// Response Details: Success with a FileDownloadResult; Forbidden; NotFound with "File not found."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with a FileDownloadResult, or the refusal.</returns>
        public async Task<ResultArgs> GetEmployerLogoAsync()
        {
            var result = new ResultArgs();
            try
            {
                var employer = await repository.GetEmployerAsync();
                byte[]? content = employer?.LogoFileName is null ? null : await fileHandler.GetFileAsync(JobPortalFilePaths.EmployerLogoFolder, employer.LogoFileName);
                if (employer?.LogoFileName is not null && content is null)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.EmployerLogoMissing, employer.LogoFileName, userContext.UserId);
                }

                if (employer is null)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = JobPortalMessages.PosterOnly;
                }
                else if (employer.LogoFileName is null || content is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = JobPortalMessages.FileNotFound;
                }
                else
                {
                    string extension = Path.GetExtension(employer.LogoFileName).ToLowerInvariant();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new FileDownloadResult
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
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.EmployerFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the about text and website of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the Employer Profile page.
        /// Request Flow: EmployerController.SaveEmployer() -> EmployerService.SaveEmployerAsync() -> IEmployerRepository.SaveEmployerAsync().
        /// Validation Details: EmployerDTOValidator ran before the action.
        /// Business Logic: The about text is sanitised (no text becomes null); the website is trimmed (empty becomes null).
        /// Response Details: Success with "Updated successfully."; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The about text and website.</param>
        /// <returns>ResultArgs with Success, or Forbidden.</returns>
        public async Task<ResultArgs> SaveEmployerAsync(EmployerDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                input.About = ConversionHelper.ToSafeRichText(input.About);
                input.Website = string.IsNullOrWhiteSpace(input.Website) ? null : input.Website.Trim();
                var saved = await repository.SaveEmployerAsync(input);
                (result.StatusCode, result.StatusMessage) = saved.Result == (int)JobManageStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly);
                result.ResultData = saved.Result == (int)JobManageStatus.Done ? saved.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.EmployerFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the logo of the poster's unit, replacing the one it had.
        /// </summary>
        /// <remarks>
        /// Purpose: Upload Logo of the Employer Profile page.
        /// Request Flow: EmployerController.SaveEmployerLogo() -> EmployerService.SaveEmployerLogoAsync() -> IFileHandlerService.SaveFileAsAsync(),
        /// IEmployerRepository.SetEmployerLogoAsync(), IFileHandlerService.DeleteFile().
        /// Validation Details: EmployerLogoDTOValidator ran before the action (JPEG, PNG or WebP by the first bytes and the extension, at most 2 MB).
        /// Business Logic: The file is stored first under a server-chosen name, then recorded; when the procedure refuses or fails, the new file is removed; after
        /// the record, the logo it replaced is removed.
        /// Response Details: Success with "Updated successfully."; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The image.</param>
        /// <returns>ResultArgs with Success, or Forbidden.</returns>
        public async Task<ResultArgs> SaveEmployerLogoAsync(EmployerLogoDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(input.File);
            var result = new ResultArgs();
            string fileName = $"{Guid.NewGuid():N}{Path.GetExtension(input.File.FileName).ToLowerInvariant()}";
            string path = Path.Combine(JobPortalFilePaths.EmployerLogoFolder, fileName);
            try
            {
                await fileHandler.SaveFileAsAsync(input.File, JobPortalFilePaths.EmployerLogoFolder, fileName);
                JobManageResult saved;
                try
                {
                    saved = await repository.SetEmployerLogoAsync(fileName);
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
                    fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.EmployerLogoFolder, saved.OldFileName));
                }

                (result.StatusCode, result.StatusMessage) = saved.Result == (int)JobManageStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly);
                result.ResultData = saved.Result == (int)JobManageStatus.Done ? saved.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.EmployerFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the logo of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove Logo of the Employer Profile page.
        /// Request Flow: EmployerController.DeleteEmployerLogo() -> EmployerService.DeleteEmployerLogoAsync() -> IEmployerRepository.SetEmployerLogoAsync(),
        /// IFileHandlerService.DeleteFile().
        /// Business Logic: The record is cleared first, then the file removed; a unit with no logo answers NotFound.
        /// Response Details: Success with "Removed successfully."; Forbidden; NotFound with "File not found."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> DeleteEmployerLogoAsync()
        {
            var result = new ResultArgs();
            try
            {
                var removed = await repository.SetEmployerLogoAsync(null);
                if (removed.Result == (int)JobManageStatus.Done && removed.OldFileName is not null)
                {
                    fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.EmployerLogoFolder, removed.OldFileName));
                }

                (result.StatusCode, result.StatusMessage) = (JobManageStatus)removed.Result switch
                {
                    JobManageStatus.Done when removed.OldFileName is not null => (ErrorCodes.Success, JobPortalMessages.FileRemoved),
                    JobManageStatus.Done => (ErrorCodes.NotFound, JobPortalMessages.FileNotFound),
                    JobManageStatus.NotFound or JobManageStatus.NotPoster or JobManageStatus.HiringNotAllowed or JobManageStatus.WrongState or JobManageStatus.ClosingDatePassed or JobManageStatus.LookupInvalid or JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    _ => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)
                };
                result.ResultData = result.StatusCode == ErrorCodes.Success ? removed.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.EmployerFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
