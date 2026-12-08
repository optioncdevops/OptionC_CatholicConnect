namespace CatholicConnect.JobPortal.Application.Services.Resume
{
    /// <summary>
    /// My Résumés of the signed-in Job Seeker (phase JP3, PHASE.md D3-7; JP-D11, JP-D21).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the My Résumés page: checks the size and the type of an upload (by the extension and the first bytes), stores the file under the
    ///   service file root with a server-chosen name in the JP1a file order, serves it only to the owner under its display name and maps the procedure outcomes
    ///   (SeekerStatus) to catalog messages. Stored names never leave the API.
    /// </summary>
    public class ResumeService(IResumeRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ResumeService> logger): IResumeService
    {
        #region GET Methods

        /// <summary>
        /// Returns the résumés of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: The list of My Résumés.
        /// Request Flow: ResumeController.GetResumes() -> ResumeService.GetResumesAsync() -> IResumeRepository.GetResumesAsync().
        /// Business Logic: At most 5 rows, the default first, then the newest.
        /// Response Details: Success with "Data retrieved successfully." and the list; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the list of ResumeResult.</returns>
        public async Task<ResultArgs> GetResumesAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetResumesAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ResumeFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the file of one résumé of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: Download of My Résumés (owner only).
        /// Request Flow: ResumeController.GetResumeFile() -> ResumeService.GetResumeFileAsync() -> IResumeRepository.GetResumeFileAsync(), IFileHandlerService.GetFileAsync().
        /// Business Logic: The procedure returns the row only for the account of the token, so a résumé of another account answers NotFound like an unknown id.
        /// The download is named "{name}.{type}"; the content type follows the type the upload checked. A row naming a missing file is logged.
        /// Response Details: Success with a FileDownloadResult; NotFound with "Résumé not found." or "File not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The résumé id.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        public async Task<ResultArgs> GetResumeFileAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var resume = await repository.GetResumeFileAsync(id);
                byte[]? content = resume is null ? null : await fileHandler.GetFileAsync(JobPortalFilePaths.ResumeFolder, resume.FileName);
                if (resume is not null && content is null)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.ResumeFileMissing, resume.FileName, id);
                }

                (result.StatusCode, result.StatusMessage) = resume is null ? (ErrorCodes.NotFound, JobPortalMessages.ResumeNotFound)
                    : content is null ? (ErrorCodes.NotFound, JobPortalMessages.FileNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = resume is null || content is null ? null : new FileDownloadResult
                {
                    Content = content,
                    FileName = $"{resume.Name}.{resume.FileType}",
                    ContentType = resume.FileType switch
                    {
                        ResumeLimits.DocType => ResumeLimits.DocContentType,
                        ResumeLimits.DocxType => ResumeLimits.DocxContentType,
                        _ => ResumeLimits.PdfContentType
                    }
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ResumeFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores and records an uploaded résumé.
        /// </summary>
        /// <remarks>
        /// Purpose: Upload of My Résumés.
        /// Request Flow: ResumeController.UploadResume() -> ResumeService.UploadResumeAsync() -> IFileHandlerService.SaveFileAsAsync(),
        /// IResumeRepository.InsertResumeAsync(), IFileHandlerService.DeleteFile().
        /// Validation Details: ResumeUploadDTOValidator ran before the action (a file that is not empty, the display name). The size and the type are checked here
        /// so that they answer 413 and 415 (the validator answers only 400).
        /// Business Logic: Larger than 5 MB answers 413; a file whose extension and content do not agree answers 415 (ResumeUploadDTO.FileTypeByContent: a PDF by
        /// its signature, a DOC only when its compound file holds the "WordDocument" stream, a DOCX only when it is a readable, bounded zip holding
        /// "[Content_Types].xml" and "word/document.xml"; any other zip or OLE file renamed is refused). The file is stored first under a server-chosen name, then
        /// recorded; the procedure checks the count of 5 under a lock; when the save, the insert or the procedure fails or refuses, the new file is removed.
        /// Response Details: Created with "Saved successfully." and { id }; PayloadTooLarge; UnsupportedMediaType; Conflict (already 5); UnprocessableEntity;
        /// Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The file and the optional display name.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        public async Task<ResultArgs> UploadResumeAsync(ResumeUploadDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(input.File);
            var result = new ResultArgs();
            try
            {
                string? fileType = input.File.Length > ResumeLimits.MaxBytes ? null : input.FileTypeByContent();
                if (input.File.Length > ResumeLimits.MaxBytes || fileType is null)
                {
                    (result.StatusCode, result.StatusMessage) = input.File.Length > ResumeLimits.MaxBytes ? (ErrorCodes.PayloadTooLarge, JobPortalMessages.ResumeTooLarge) : (ErrorCodes.UnsupportedMediaType, JobPortalMessages.ResumeTypeInvalid);
                    return result;
                }

                var record = new ResumeRecordDTO { Name = input.DisplayName(), FileName = $"{Guid.NewGuid():N}.{fileType}", FileType = fileType, SizeBytes = input.File.Length };
                string path = Path.Combine(JobPortalFilePaths.ResumeFolder, record.FileName);
                SeekerResult saved;
                try
                {
                    record.FileName = await fileHandler.SaveFileAsAsync(input.File, JobPortalFilePaths.ResumeFolder, record.FileName);
                    path = Path.Combine(JobPortalFilePaths.ResumeFolder, record.FileName);
                    saved = await repository.InsertResumeAsync(record);
                }
                catch (Exception)
                {
                    fileHandler.DeleteFile(path);
                    throw;
                }

                if (saved.Result <= 0)
                {
                    fileHandler.DeleteFile(path);
                }

                (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (SeekerStatus)saved.Result switch
                {
                    SeekerStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.SeekerValueInvalid),
                    SeekerStatus.ResumeLimit => (ErrorCodes.Conflict, JobPortalMessages.ResumeLimitReached),
                    SeekerStatus.Done or SeekerStatus.NotFound or SeekerStatus.LookupInvalid or SeekerStatus.OpenToWorkAdultsOnly => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result > 0 ? new ResumeSavedResult { Id = saved.Result } : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ResumeFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a résumé of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: Rename of My Résumés.
        /// Request Flow: ResumeController.RenameResume() -> ResumeService.RenameResumeAsync() -> IResumeRepository.RenameResumeAsync().
        /// Validation Details: ResumeRenameDTOValidator ran before the action.
        /// Response Details: Success with "Updated successfully."; NotFound; Forbidden; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The résumé id and its new name.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> RenameResumeAsync(ResumeRenameDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.RenameResumeAsync(input);
                (result.StatusCode, result.StatusMessage) = (SeekerStatus)saved.Result switch
                {
                    SeekerStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                    SeekerStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.ResumeNotFound),
                    SeekerStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.SeekerValueInvalid),
                    SeekerStatus.LookupInvalid or SeekerStatus.ResumeLimit or SeekerStatus.OpenToWorkAdultsOnly => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)SeekerStatus.Done ? input.Id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ResumeFailed, userContext.UserId, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Makes a résumé of the signed-in account the default.
        /// </summary>
        /// <remarks>
        /// Purpose: Set as Default of My Résumés.
        /// Request Flow: ResumeController.SetDefaultResume() -> ResumeService.SetDefaultResumeAsync() -> IResumeRepository.SetDefaultResumeAsync().
        /// Business Logic: One update turns the old default off and the new one on, under the account lock.
        /// Response Details: Success with "Default résumé updated successfully."; NotFound; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The résumé id.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SetDefaultResumeAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SetDefaultResumeAsync(id);
                (result.StatusCode, result.StatusMessage) = (SeekerStatus)saved.Result switch
                {
                    SeekerStatus.Done => (ErrorCodes.Success, JobPortalMessages.ResumeDefaultSet),
                    SeekerStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.ResumeNotFound),
                    SeekerStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerStatus.Invalid or SeekerStatus.LookupInvalid or SeekerStatus.ResumeLimit or SeekerStatus.OpenToWorkAdultsOnly => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)SeekerStatus.Done ? id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ResumeFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a résumé of the signed-in account and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of My Résumés.
        /// Request Flow: ResumeController.DeleteResume() -> ResumeService.DeleteResumeAsync() -> IResumeRepository.DeleteResumeAsync(), IFileHandlerService.DeleteFile().
        /// Business Logic: The row is deleted first (the newest remaining becomes the default when the default goes), then the file is removed after the commit; a file that
        /// cannot be removed is logged and the delete still answers success (the row is gone).
        /// Response Details: Success with "Deleted successfully."; NotFound; Forbidden; InternalServerError with "Failed to delete record." or (logged) the
        /// general text.
        /// </remarks>
        /// <param name="id">The résumé id.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> DeleteResumeAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var removed = await repository.DeleteResumeAsync(id);
                if (removed.Result == (int)SeekerStatus.Done && removed.OldFileName is not null)
                {
                    try
                    {
                        fileHandler.DeleteFile(Path.Combine(JobPortalFilePaths.ResumeFolder, removed.OldFileName));
                    }
                    catch (Exception fileError)
                    {
                        AppLogger.LogError(logger, fileError, JobPortalLogMessages.ResumeFileDeleteFailed, removed.OldFileName, id);
                    }
                }

                (result.StatusCode, result.StatusMessage) = (SeekerStatus)removed.Result switch
                {
                    SeekerStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                    SeekerStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.ResumeNotFound),
                    SeekerStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerStatus.Invalid or SeekerStatus.LookupInvalid or SeekerStatus.ResumeLimit or SeekerStatus.OpenToWorkAdultsOnly => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                };
                result.ResultData = removed.Result == (int)SeekerStatus.Done ? id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ResumeFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
