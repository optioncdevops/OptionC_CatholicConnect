namespace CatholicConnect.Diocese.Application.Services.Priest
{
    /// <summary>
    /// Business-logic implementation of IPriestService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Pastors screens, maps the procedure results to catalog messages and explicit status codes, stores and removes the photo and signature
    ///   files under the service file root, computes the experience text of the history and logs failures; the diocese and the user are the signed-in user's.
    /// </summary>
    public class PriestService(IPriestRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<PriestService> logger): IPriestService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's pastors.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pastors Details list.
        /// Request Flow: PriestController.GetPriests() -> PriestService.GetPriestListAsync() -> IPriestRepository.GetPriestListAsync().
        /// Validation Details: PriestQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given (the validator owns the limits).
        /// Repository Interaction: Calls IPriestRepository.GetPriestListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetPriestListAsync(PriestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetPriestListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetPriestsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one pastor with the sacraments, education, formation and history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Pastor form.
        /// Request Flow: PriestController.GetPriest() -> PriestService.GetPriestByIdAsync() -> IPriestRepository.GetPriestByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Fills the experience text of every posting (a posting that still runs is counted to today); a person of another diocese answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IPriestRepository.GetPriestByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>ResultArgs containing the pastor.</returns>
        public async Task<ResultArgs> GetPriestByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var detail = await repository.GetPriestByIdAsync(id);
                    foreach (var posting in detail?.History ?? [])
                    {
                        posting.ExperienceText = ConversionHelper.ToExperienceText(posting.DateFrom, posting.DateTo ?? DateTime.UtcNow);
                    }

                    result.StatusCode = detail is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = detail is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = detail;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetPriestFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the Add and Edit Pastor form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form.
        /// Request Flow: PriestController.GetPriestOptions() -> PriestService.GetPriestOptionsAsync() -> IPriestRepository.GetPriestOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; every list is bounded and returned whole.
        /// Repository Interaction: Calls IPriestRepository.GetPriestOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetPriestOptionsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetPriestOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetPriestOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the form.
        /// Request Flow: PriestController.GetPriestPhoto() -> PriestService.GetPhotoAsync() -> IPriestRepository.GetFileNamesAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a pastor without a photo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IPriestRepository.GetFileNamesAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetPhotoAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var names = await repository.GetFileNamesAsync(id);
                    string? name = names?.PhotoFileName;
                    byte[]? content = name is null ? null : await fileHandler.GetFileAsync(DioceseFilePaths.PriestPhotoFolder, name);
                    if (name is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DioceseLogMessages.PriestFileMissing, name, id);
                    }

                    if (name is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = string.Equals(Path.GetExtension(name), DioceseSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? DioceseFilePaths.PngContentType : DioceseFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.PriestFileFailed, id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the signature of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the signature on the form.
        /// Request Flow: PriestController.GetPriestSignature() -> PriestService.GetSignatureAsync() -> IPriestRepository.GetFileNamesAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a pastor without a signature, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IPriestRepository.GetFileNamesAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetSignatureAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var names = await repository.GetFileNamesAsync(id);
                    string? name = names?.SignatureFileName;
                    byte[]? content = name is null ? null : await fileHandler.GetFileAsync(DioceseFilePaths.PriestSignatureFolder, name);
                    if (name is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DioceseLogMessages.PriestFileMissing, name, id);
                    }

                    if (name is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = string.Equals(Path.GetExtension(name), DioceseSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? DioceseFilePaths.PngContentType : DioceseFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.PriestFileFailed, id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: PriestController.SavePriest() -> PriestService.AddPriestAsync() -> IPriestRepository.AddPriestAsync().
        /// Validation Details: PriestDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); the other results are mapped to a status and a message by PriestStatusMap. The password is passed only with sign-in access.
        /// Repository Interaction: Calls IPriestRepository.AddPriestAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new pastor.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddPriestAsync(PriestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    int saved = await repository.AddPriestAsync(input, input.HasPortalAccess ? input.Password : null);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : PriestStatusMap.Describe((PriestSaveStatus)saved, ErrorMessages.SavedSuccessfully);
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SavePriestFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: PriestController.UpdatePriest() -> PriestService.UpdatePriestAsync() -> IPriestRepository.UpdatePriestAsync().
        /// Validation Details: PriestUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; an empty password (or no sign-in access) keeps the current one; the other results are mapped by PriestStatusMap.
        /// Repository Interaction: Calls IPriestRepository.UpdatePriestAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdatePriestAsync(PriestUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    var status = await repository.UpdatePriestAsync(input, input.HasPortalAccess && !string.IsNullOrEmpty(input.Password) ? input.Password : null);
                    (result.StatusCode, result.StatusMessage) = PriestStatusMap.Describe(status, ErrorMessages.UpdatedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdatePriestFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores an uploaded photo and records it for the pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of the form.
        /// Request Flow: PriestController.SavePriestPhoto() -> PriestService.SavePhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IPriestRepository.SavePhotoNameAsync().
        /// Validation Details: PriestPhotoDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the photo folder, records it and removes the file it replaces; the new file of a failed save is removed.
        /// Repository Interaction: Calls IPriestRepository.SavePhotoNameAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The pastor and the uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SavePhotoAsync(PriestPhotoDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || input.Image is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : DioceseMessages.ImageRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.Image, DioceseFilePaths.PriestPhotoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                    var saved = await repository.SavePhotoNameAsync(input.Id, storedName);
                    (result.StatusCode, result.StatusMessage) = saved.Result == (int)PriestSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                    staleFile = saved.Result == (int)PriestSaveStatus.Done ? saved.PreviousFileName : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.PriestFileFailed, input.Id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.PriestPhotoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.PriestFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Stores an uploaded signature and records it for the pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: The signature upload of the form.
        /// Request Flow: PriestController.SavePriestSignature() -> PriestService.SaveSignatureAsync() -> IFileHandlerService.SaveFileAsAsync() and IPriestRepository.SaveSignatureNameAsync().
        /// Validation Details: PriestSignatureDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the signature folder, records it and removes the file it replaces; the new file of a failed save is removed.
        /// Repository Interaction: Calls IPriestRepository.SaveSignatureNameAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The pastor and the uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveSignatureAsync(PriestSignatureDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || input.Image is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : DioceseMessages.ImageRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.Image, DioceseFilePaths.PriestSignatureFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                    var saved = await repository.SaveSignatureNameAsync(input.Id, storedName);
                    (result.StatusCode, result.StatusMessage) = saved.Result == (int)PriestSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                    staleFile = saved.Result == (int)PriestSaveStatus.Done ? saved.PreviousFileName : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.PriestFileFailed, input.Id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.PriestSignatureFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.PriestFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a pastor (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: PriestController.DeletePriest() -> PriestService.DeletePriestAsync() -> IPriestRepository.DeletePriestAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; a referred pastor (pastor or clergy of a parish, vicar of a vicariate) is a Conflict with its message; the other results are mapped by PriestStatusMap.
        /// Repository Interaction: Calls IPriestRepository.DeletePriestAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeletePriestAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var status = await repository.DeletePriestAsync(id);
                    (result.StatusCode, result.StatusMessage) = PriestStatusMap.Describe(status, ErrorMessages.DeleteSuccess);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeletePriestFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the photo of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo removal of the form.
        /// Request Flow: PriestController.DeletePriestPhoto() -> PriestService.DeletePhotoAsync() -> IPriestRepository.ClearPhotoNameAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the recorded name and removes the file; a pastor without a photo answers NotFound.
        /// Repository Interaction: Calls IPriestRepository.ClearPhotoNameAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeletePhotoAsync(int id)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var cleared = await repository.ClearPhotoNameAsync(id);
                    bool removed = cleared.Result == (int)PriestSaveStatus.Done && cleared.PreviousFileName is not null;
                    (result.StatusCode, result.StatusMessage) = removed ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                    staleFile = removed ? cleared.PreviousFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.PriestFileFailed, id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.PriestPhotoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.PriestFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Removes the signature of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: The signature removal of the form.
        /// Request Flow: PriestController.DeletePriestSignature() -> PriestService.DeleteSignatureAsync() -> IPriestRepository.ClearSignatureNameAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the recorded name and removes the file; a pastor without a signature answers NotFound.
        /// Repository Interaction: Calls IPriestRepository.ClearSignatureNameAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSignatureAsync(int id)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var cleared = await repository.ClearSignatureNameAsync(id);
                    bool removed = cleared.Result == (int)PriestSaveStatus.Done && cleared.PreviousFileName is not null;
                    (result.StatusCode, result.StatusMessage) = removed ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                    staleFile = removed ? cleared.PreviousFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.PriestFileFailed, id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.PriestSignatureFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.PriestFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
