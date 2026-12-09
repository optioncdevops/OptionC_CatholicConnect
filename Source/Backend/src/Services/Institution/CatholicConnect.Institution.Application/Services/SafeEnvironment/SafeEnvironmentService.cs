namespace CatholicConnect.Institution.Application.Services.SafeEnvironment
{
    /// <summary>
    /// Business-logic implementation of ISafeEnvironmentService for the Institution microservice (Safe Environment, Institutions phase IN5).
    /// Service Responsibility:
    /// - Stores an uploaded copy under a server-chosen name in StaffTrackingLimits.CopyFolder (below the service's ApplicationFilePath:Doc_BasePath) before the row, removes
    ///   the new copy when the row is refused or fails, removes the replaced, removed or deleted copy after the row, serves a copy only through its row (the token's
    ///   institution), maps the procedure outcomes to catalog messages and owns every ResultArgs.
    /// </summary>
    public class SafeEnvironmentService(ISafeEnvironmentRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<SafeEnvironmentService> logger): ISafeEnvironmentService
    {
        #region GET Methods

        /// <summary>
        /// Returns the safe-environment record and status of the person of a staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Safe Environment tab of Staff Details.
        /// Request Flow: SafeEnvironmentController.GetSafeEnvironment() -> SafeEnvironmentService.GetAsync() -> ISafeEnvironmentRepository.GetAsync().
        /// Validation Details: FeatureAccessFilter checked the Safe Environment right; the token must carry an account and an institution.
        /// Business Logic: A staff row of another institution answers NotFound; a person without a record answers Success with Id null and status 4 Not Cleared.
        /// Repository Interaction: Calls ISafeEnvironmentRepository.GetAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the record; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>ResultArgs containing a SafeEnvironmentResult.</returns>
        public async Task<ResultArgs> GetAsync(int staffId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var record = await repository.GetAsync(staffId);
                    result.StatusCode = record is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = record is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = record;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.GetRecordsFailed, staffId, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the copy of a record.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download action of the Safe Environment tab; the browser never receives a path.
        /// Request Flow: SafeEnvironmentController.GetSafeEnvironmentFile() -> SafeEnvironmentService.GetFileAsync() -> ISafeEnvironmentRepository.GetFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: FeatureAccessFilter checked the Safe Environment right; the token must carry an account and an institution.
        /// Business Logic: The row is found by record and institution; the stored name comes from that row, never from the request.
        /// Repository Interaction: Calls ISafeEnvironmentRepository.GetFileAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound (no row, no copy, or the file is missing: logged); InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The record identifier.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        public async Task<ResultArgs> GetFileAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var file = await repository.GetFileAsync(id);
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(StaffTrackingLimits.CopyFolder, file.FileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, StaffTrackingLogMessages.CopyMissing, id, userContext.InstitutionId);
                    }

                    if (file is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult { Content = content, ContentType = file.ContentType, FileName = file.OriginalFileName };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.GetCopyFailed, id, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds the record of a person with an optional copy.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of a new safe-environment record.
        /// Request Flow: SafeEnvironmentController.SaveSafeEnvironment() -> SafeEnvironmentService.AddAsync() -> IFileHandlerService.SaveFileAsAsync() and ISafeEnvironmentRepository.AddAsync().
        /// Validation Details: SafeEnvironmentDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on Safe Environment; the token must carry an account and
        /// an institution; a copy is checked again here (PDF, JPEG or PNG by extension and first bytes; another kind is BadRequest and never stored).
        /// Business Logic: Stores the copy as "{GUID}{extension}", then the row; a refused or failed row removes the stored copy. One record per person (-2).
        /// Repository Interaction: Calls ISafeEnvironmentRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; BadRequest; NotFound; Conflict (already recorded); UnprocessableEntity
        /// (dates); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff row, the fields and the copy.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(SafeEnvironmentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            bool keep = false;
            try
            {
                string? contentType = null;
                if (input.File is { Length: > 0 } file)
                {
                    byte[] header = new byte[CongregationLimits.SignatureLength];
                    using var stream = file.OpenReadStream();
                    int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                    contentType = CongregationLimits.DocumentContentType(file.FileName, header.AsSpan(0, read));
                }

                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (input.File is { Length: > 0 } && contentType is null)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = InstitutionDocumentMessages.FileInvalidType;
                }
                else
                {
                    StaffTrackingCopyDTO? copy = null;
                    if (input.File is { Length: > 0 } upload && contentType is not null)
                    {
                        storedName = await fileHandler.SaveFileAsAsync(upload, StaffTrackingLimits.CopyFolder, $"{Guid.NewGuid():N}{Path.GetExtension(upload.FileName).ToLowerInvariant()}");
                        copy = new StaffTrackingCopyDTO { FileName = storedName, OriginalFileName = Path.GetFileName(upload.FileName), ContentType = contentType, SizeBytes = (int)upload.Length };
                    }

                    var record = new SafeEnvironmentRecordDTO
                    {
                        StaffId = input.StaffId,
                        BackgroundCheckOn = input.BackgroundCheckOn,
                        BackgroundCheckResult = input.BackgroundCheckResult,
                        TrainingProgram = input.TrainingProgram,
                        TrainingCompletedOn = input.TrainingCompletedOn,
                        RenewalDueOn = input.RenewalDueOn,
                        Notes = input.Notes,
                        Copy = copy
                    };
                    int saved = await repository.AddAsync(record);
                    keep = saved > 0;
                    (result.StatusCode, result.StatusMessage) = keep ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (StaffTrackingOutcome)saved switch
                    {
                        StaffTrackingOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffTrackingOutcome.AlreadyRecorded => (ErrorCodes.Conflict, StaffTrackingMessages.AlreadyRecorded),
                        StaffTrackingOutcome.DatesInvalid => (ErrorCodes.UnprocessableEntity, StaffTrackingMessages.RenewalBeforeTraining),
                        StaffTrackingOutcome.Done or StaffTrackingOutcome.CredentialTypeInvalid or StaffTrackingOutcome.MilestoneAwarded => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = keep ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.SaveRecordFailed, 0, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (!keep && storedName is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(StaffTrackingLimits.CopyFolder, storedName));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, StaffTrackingLogMessages.CopyCleanupFailed, storedName);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a record; a new copy replaces the old one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an existing safe-environment record (a renewal: new training date, new renewal date, new copy).
        /// Request Flow: SafeEnvironmentController.UpdateSafeEnvironment() -> SafeEnvironmentService.UpdateAsync() -> IFileHandlerService.SaveFileAsAsync() and ISafeEnvironmentRepository.UpdateAsync().
        /// Validation Details: SafeEnvironmentUpdateDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on Safe Environment; the token must carry an
        /// account and an institution; a new copy is checked again here.
        /// Business Logic: A new copy is stored first; RemoveFile clears the present copy; after a done update the replaced or removed copy is deleted, after a refusal the new
        /// copy is deleted (a cleanup failure is logged and never changes the answer). A record of another institution answers NotFound.
        /// Repository Interaction: Calls ISafeEnvironmentRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; UnprocessableEntity (dates); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The record, the fields, a new copy or RemoveFile.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(SafeEnvironmentUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            bool keep = false;
            try
            {
                string? contentType = null;
                if (input.File is { Length: > 0 } file)
                {
                    byte[] header = new byte[CongregationLimits.SignatureLength];
                    using var stream = file.OpenReadStream();
                    int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                    contentType = CongregationLimits.DocumentContentType(file.FileName, header.AsSpan(0, read));
                }

                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (input.File is { Length: > 0 } && contentType is null)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = InstitutionDocumentMessages.FileInvalidType;
                }
                else
                {
                    StaffTrackingCopyDTO? copy = null;
                    if (input.File is { Length: > 0 } upload && contentType is not null)
                    {
                        storedName = await fileHandler.SaveFileAsAsync(upload, StaffTrackingLimits.CopyFolder, $"{Guid.NewGuid():N}{Path.GetExtension(upload.FileName).ToLowerInvariant()}");
                        copy = new StaffTrackingCopyDTO { FileName = storedName, OriginalFileName = Path.GetFileName(upload.FileName), ContentType = contentType, SizeBytes = (int)upload.Length };
                    }

                    var record = new SafeEnvironmentRecordDTO
                    {
                        Id = input.Id,
                        BackgroundCheckOn = input.BackgroundCheckOn,
                        BackgroundCheckResult = input.BackgroundCheckResult,
                        TrainingProgram = input.TrainingProgram,
                        TrainingCompletedOn = input.TrainingCompletedOn,
                        RenewalDueOn = input.RenewalDueOn,
                        Notes = input.Notes,
                        Copy = copy,
                        RemoveFile = copy is null && input.RemoveFile
                    };
                    var written = await repository.UpdateAsync(record);
                    keep = (StaffTrackingOutcome)written.Result == StaffTrackingOutcome.Done;
                    staleFile = keep ? written.FileName : null;
                    (result.StatusCode, result.StatusMessage) = (StaffTrackingOutcome)written.Result switch
                    {
                        StaffTrackingOutcome.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        StaffTrackingOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffTrackingOutcome.DatesInvalid => (ErrorCodes.UnprocessableEntity, StaffTrackingMessages.RenewalBeforeTraining),
                        StaffTrackingOutcome.AlreadyRecorded or StaffTrackingOutcome.CredentialTypeInvalid or StaffTrackingOutcome.MilestoneAwarded => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.SaveRecordFailed, input.Id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            string? cleanup = keep ? staleFile : storedName;
            if (!string.IsNullOrEmpty(cleanup))
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(StaffTrackingLimits.CopyFolder, cleanup));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, StaffTrackingLogMessages.CopyCleanupFailed, cleanup);
                }
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a record and its copy.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Safe Environment tab.
        /// Request Flow: SafeEnvironmentController.DeleteSafeEnvironment() -> SafeEnvironmentService.DeleteAsync() -> ISafeEnvironmentRepository.DeleteAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: FeatureAccessFilter checked Read/Write on Safe Environment; the token must carry an account and an institution.
        /// Business Logic: Soft delete of the row; the copy is then removed from the folder (backend 0.18; a failure there is logged and never changes the answer).
        /// Repository Interaction: Calls ISafeEnvironmentRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The record identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int id)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var deleted = await repository.DeleteAsync(id);
                    bool done = (StaffTrackingOutcome)deleted.Result == StaffTrackingOutcome.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                    staleFile = done ? deleted.FileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.DeleteRecordFailed, id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (!string.IsNullOrEmpty(staleFile))
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(StaffTrackingLimits.CopyFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, StaffTrackingLogMessages.CopyCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
