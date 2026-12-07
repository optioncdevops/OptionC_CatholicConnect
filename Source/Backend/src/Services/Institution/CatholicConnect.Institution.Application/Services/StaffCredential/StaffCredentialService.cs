namespace CatholicConnect.Institution.Application.Services.StaffCredential
{
    /// <summary>
    /// Business-logic implementation of IStaffCredentialService for the Institution microservice (Licences And Certifications, Catechist Certification, Institutions phase IN5).
    /// Service Responsibility:
    /// - Stores an uploaded copy under a server-chosen name in StaffTrackingLimits.CopyFolder (below the service's ApplicationFilePath:Doc_BasePath) before the row, removes
    ///   the new copy when the row is refused or fails, removes the replaced, removed or deleted copy after the row, serves a copy only through its row (the token's
    ///   institution), maps the procedure outcomes to catalog messages and owns every ResultArgs.
    /// </summary>
    public class StaffCredentialService(IStaffCredentialRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<StaffCredentialService> logger): IStaffCredentialService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of a person's licences and certifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The lists of the Licences And Certifications and Catechist Certification tabs.
        /// Request Flow: StaffCredentialController.GetStaffCredentials() -> StaffCredentialService.GetListAsync() -> IStaffCredentialRepository.GetListAsync().
        /// Validation Details: StaffCredentialQueryDTOValidator ran before the action; FeatureAccessFilter checked the Licences And Certifications right; the token must carry
        /// an account and an institution.
        /// Business Logic: The query is passed on as given; a staff row of another institution gives an empty page.
        /// Repository Interaction: Calls IStaffCredentialRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The person's staff row, the kind, paging, search and sort.</param>
        /// <returns>ResultArgs containing a PagedResult of StaffCredentialResult.</returns>
        public async Task<ResultArgs> GetListAsync(StaffCredentialQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.GetRecordsFailed, query.StaffId, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one licence or certification with its notes.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of a licence or certification.
        /// Request Flow: StaffCredentialController.GetStaffCredentialById() -> StaffCredentialService.GetByIdAsync() -> IStaffCredentialRepository.GetByIdAsync().
        /// Validation Details: FeatureAccessFilter checked the Licences And Certifications right; the token must carry an account and an institution.
        /// Business Logic: A record of another institution answers NotFound.
        /// Repository Interaction: Calls IStaffCredentialRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the record; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The record identifier.</param>
        /// <returns>ResultArgs containing a StaffCredentialDetailResult.</returns>
        public async Task<ResultArgs> GetByIdAsync(int id)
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
                    var record = await repository.GetByIdAsync(id);
                    result.StatusCode = record is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = record is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = record;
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

        /// <summary>
        /// Returns the active credential types of a kind and Other, or every active type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type select of the dialogs.
        /// Request Flow: StaffCredentialController.GetCredentialTypes() -> StaffCredentialService.GetTypesAsync() -> IStaffCredentialRepository.GetTypesAsync().
        /// Validation Details: The kind is checked by the controller's binding (byte); FeatureAccessFilter checked the right; the token must carry an account and an institution.
        /// Business Logic: The fixed list of README 5.5 (script 682).
        /// Repository Interaction: Calls IStaffCredentialRepository.GetTypesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the types; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="credentialKind">The kind, or null.</param>
        /// <returns>ResultArgs containing a list of CredentialTypeResult.</returns>
        public async Task<ResultArgs> GetTypesAsync(byte? credentialKind)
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
                    result.ResultData = await repository.GetTypesAsync(credentialKind);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.GetRecordsFailed, 0, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the copy of a record.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download action of the tabs; the browser never receives a path.
        /// Request Flow: StaffCredentialController.GetStaffCredentialFile() -> StaffCredentialService.GetFileAsync() -> IStaffCredentialRepository.GetFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: FeatureAccessFilter checked the Licences And Certifications right; the token must carry an account and an institution.
        /// Business Logic: The row is found by record and institution; the stored name comes from that row, never from the request.
        /// Repository Interaction: Calls IStaffCredentialRepository.GetFileAsync().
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
        /// Adds a licence or certification with an optional copy.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of a new licence, certification or catechist certification.
        /// Request Flow: StaffCredentialController.SaveStaffCredential() -> StaffCredentialService.AddAsync() -> IFileHandlerService.SaveFileAsAsync() and IStaffCredentialRepository.AddAsync().
        /// Validation Details: StaffCredentialDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on Licences And Certifications; the token must carry an
        /// account and an institution; a copy is checked again here (PDF, JPEG or PNG by extension and first bytes).
        /// Business Logic: Stores the copy as "{GUID}{extension}", then the row; a refused or failed row removes the stored copy.
        /// Repository Interaction: Calls IStaffCredentialRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; BadRequest; NotFound; UnprocessableEntity (type, dates); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff row, the kind, the fields and the copy.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(StaffCredentialDTO input)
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

                    var record = new StaffCredentialRecordDTO
                    {
                        StaffId = input.StaffId,
                        CredentialKind = input.CredentialKind,
                        CredentialTypeId = input.CredentialTypeId,
                        Number = input.Number,
                        IssuedBy = input.IssuedBy,
                        Level = input.Level,
                        Hours = input.Hours,
                        IssuedOn = input.IssuedOn,
                        ExpiresOn = input.ExpiresOn,
                        Notes = input.Notes,
                        Copy = copy
                    };
                    int saved = await repository.AddAsync(record);
                    keep = saved > 0;
                    (result.StatusCode, result.StatusMessage) = keep ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (StaffTrackingOutcome)saved switch
                    {
                        StaffTrackingOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffTrackingOutcome.CredentialTypeInvalid => (ErrorCodes.UnprocessableEntity, StaffTrackingMessages.CredentialTypeInvalid),
                        StaffTrackingOutcome.DatesInvalid => (ErrorCodes.UnprocessableEntity, StaffTrackingMessages.ExpiresBeforeIssued),
                        StaffTrackingOutcome.Done or StaffTrackingOutcome.AlreadyRecorded or StaffTrackingOutcome.MilestoneAwarded => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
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
        /// Changes a licence or certification; a new copy replaces the old one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an existing licence or certification (a renewal included).
        /// Request Flow: StaffCredentialController.UpdateStaffCredential() -> StaffCredentialService.UpdateAsync() -> IFileHandlerService.SaveFileAsAsync() and IStaffCredentialRepository.UpdateAsync().
        /// Validation Details: StaffCredentialUpdateDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on Licences And Certifications; the token must
        /// carry an account and an institution; a new copy is checked again here.
        /// Business Logic: The kind is kept. A new copy is stored first; RemoveFile clears the present copy; after a done update the replaced or removed copy is deleted, after
        /// a refusal the new copy is deleted (a cleanup failure is logged and never changes the answer).
        /// Repository Interaction: Calls IStaffCredentialRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; UnprocessableEntity (type, dates); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The record, the fields, a new copy or RemoveFile.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(StaffCredentialUpdateDTO input)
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

                    var record = new StaffCredentialRecordDTO
                    {
                        Id = input.Id,
                        CredentialTypeId = input.CredentialTypeId,
                        Number = input.Number,
                        IssuedBy = input.IssuedBy,
                        Level = input.Level,
                        Hours = input.Hours,
                        IssuedOn = input.IssuedOn,
                        ExpiresOn = input.ExpiresOn,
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
                        StaffTrackingOutcome.CredentialTypeInvalid => (ErrorCodes.UnprocessableEntity, StaffTrackingMessages.CredentialTypeInvalid),
                        StaffTrackingOutcome.DatesInvalid => (ErrorCodes.UnprocessableEntity, StaffTrackingMessages.ExpiresBeforeIssued),
                        StaffTrackingOutcome.AlreadyRecorded or StaffTrackingOutcome.MilestoneAwarded => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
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
        /// Deletes a licence or certification and its copy.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the tabs.
        /// Request Flow: StaffCredentialController.DeleteStaffCredential() -> StaffCredentialService.DeleteAsync() -> IStaffCredentialRepository.DeleteAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: FeatureAccessFilter checked Read/Write on Licences And Certifications; the token must carry an account and an institution.
        /// Business Logic: Soft delete of the row; the copy is then removed from the folder (a failure there is logged and never changes the answer).
        /// Repository Interaction: Calls IStaffCredentialRepository.DeleteAsync().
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
