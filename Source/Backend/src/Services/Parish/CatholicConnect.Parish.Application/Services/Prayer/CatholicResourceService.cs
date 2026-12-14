namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the staff resources of the Parish microservice (Prayer Content, feature 132).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps the outcomes of the procedure to a status code and a catalog message, and logs and hides any exception. The right to read or change
    ///   is checked by FeatureAccessFilter before the action runs.
    /// - Checks the signature of an uploaded resource file (PDF, PNG or JPEG) and takes its extension from it, stores and removes the files under ParishFilePaths.ResourceFolder
    ///   of the service file root (server-chosen names only) and deletes a replaced or removed file after the row change.
    /// </summary>
    public class CatholicResourceService(ICatholicResourceRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<CatholicResourceService> logger): ICatholicResourceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish's own resources.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of resources on the Prayer Content tab.
        /// Request Flow: CatholicResourceController.GetCatholicResources() -> ICatholicResourceService.GetCatholicResourcesAsync() -> ICatholicResourceRepository.GetCatholicResourcesAsync().
        /// Validation Details: CatholicResourceQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the page is passed on as it arrived.
        /// Repository Interaction: Calls ICatholicResourceRepository.GetCatholicResourcesAsync().
        /// Response Details: Status 200 with a PagedResult, 401 or 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of CatholicResourceListResult.</returns>
        public async Task<ResultArgs> GetCatholicResourcesAsync(CatholicResourceQueryDTO query)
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
                    result.ResultData = await repository.GetCatholicResourcesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCatholicResourcesFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the resources.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: CatholicResourceController.SaveCatholicResource() -> ICatholicResourceService.SaveCatholicResourceAsync() -> ICatholicResourceRepository.SaveCatholicResourceAsync().
        /// Validation Details: CatholicResourceDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; an identifier of 0 adds, above 0 changes; 404 when the row is not in the caller's parish.
        /// Repository Interaction: Calls ICatholicResourceRepository.SaveCatholicResourceAsync().
        /// Response Details: Status 201 with the new id and "Saved successfully.", 200 with "Updated successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveCatholicResourceAsync(CatholicResourceDTO input)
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
                    int outcome = (await repository.SaveCatholicResourceAsync(input)).Result;
                    if (input.Id == 0)
                    {
                        result.ResultData = outcome;
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.Created, ErrorMessages.SavedSuccessfully);
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = outcome > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ParishMessages.CatholicResourceNotFound);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCatholicResourceFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores a PDF, PNG or JPEG file on one of the resources, replacing the file it had.
        /// </summary>
        /// <remarks>
        /// Purpose: The file upload of the Prayer Content resource form; a member then sees the file in a modal.
        /// Request Flow: CatholicResourceController.UploadCatholicResourceFile() -> ICatholicResourceService.UploadCatholicResourceFileAsync() -> IFileHandlerService.SaveFileAsAsync() and
        /// ICatholicResourceRepository.SetCatholicResourceFileAsync().
        /// Validation Details: CatholicResourceFileDTOValidator ran before the action (a positive id, a file of at most 10 MB with a PDF, PNG or JPEG extension and a name that fits
        /// its column); the request must carry a user; the file must start with a PDF, PNG or JPEG signature (FileSignature.DetectDocumentAsync), else nothing is stored.
        /// Business Logic: Takes the extension from the signature (never from the client), stores the file under a server-chosen name in ParishFilePaths.ResourceFolder, then
        /// records it on the row of the caller's parish; afterwards the file the row named before is deleted, or the new file when the row was not found or the call failed;
        /// a file that cannot be deleted is logged as a warning and does not change the answer.
        /// Repository Interaction: Calls ICatholicResourceRepository.SetCatholicResourceFileAsync().
        /// Response Details: Success with "Updated successfully."; BadRequest (no file); UnAuthorized; UnprocessableEntity (not a PDF, PNG or JPEG file); NotFound (not a live
        /// resource of the parish); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The resource and the file.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadCatholicResourceFileAsync(CatholicResourceFileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || input.File is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : ParishMessages.CatholicResourceFileRequired;
                }
                else
                {
                    var type = await FileSignature.DetectDocumentAsync(input.File);
                    if (type is null)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.CatholicResourceFileInvalid;
                    }
                    else
                    {
                        storedName = await fileHandler.SaveFileAsAsync(input.File, ParishFilePaths.ResourceFolder, $"{Guid.NewGuid():N}{type.Value.Extension}");
                        var saved = await repository.SetCatholicResourceFileAsync(new CatholicResourceFileSaveDTO { Id = input.Id, OriginalFileName = Path.GetFileName(input.File.FileName), StoredFileName = storedName });
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ParishMessages.CatholicResourceNotFound);
                        staleFile = saved.Result > 0 ? (string.IsNullOrEmpty(saved.PreviousStoredFileName) ? null : saved.PreviousStoredFileName) : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UploadCatholicResourceFileFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.ResourceFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.ResourceFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the resources.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: CatholicResourceController.DeleteCatholicResource() -> ICatholicResourceService.DeleteCatholicResourceAsync() -> ICatholicResourceRepository.DeleteCatholicResourceAsync().
        /// Validation Details: None; an identifier below 1 answers 404 without reaching the repository.
        /// Business Logic: A caller without a user is refused; a row that is not in the caller's parish answers 404.
        /// Repository Interaction: Calls ICatholicResourceRepository.DeleteCatholicResourceAsync().
        /// Response Details: Status 200 with "Deleted successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteCatholicResourceAsync(int id)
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
                    bool deleted = id > 0 && (await repository.DeleteCatholicResourceAsync(id)).Result > 0;
                    (result.StatusCode, result.StatusMessage) = deleted ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ParishMessages.CatholicResourceNotFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteCatholicResourceFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the file of one of the resources (the row first, then the file).
        /// </summary>
        /// <remarks>
        /// Purpose: The remove-file action of the Prayer Content resource form; the resource keeps its link, if any.
        /// Request Flow: CatholicResourceController.DeleteCatholicResourceFile() -> ICatholicResourceService.DeleteCatholicResourceFileAsync() -> ICatholicResourceRepository.ClearCatholicResourceFileAsync()
        /// and IFileHandlerService.DeleteFile().
        /// Validation Details: None; an identifier below 1 answers 404 without reaching the repository.
        /// Business Logic: A caller without a user is refused; clears the file columns of the row of the caller's parish, then deletes the file the row named (never a name from
        /// the request); a file that cannot be deleted is logged as a warning and does not fail the call; a resource without a file is answered as removed.
        /// Repository Interaction: Calls ICatholicResourceRepository.ClearCatholicResourceFileAsync().
        /// Response Details: Status 200 with "Deleted successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="id">The resource identifier.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteCatholicResourceFileAsync(int id)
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
                    var cleared = id > 0 ? await repository.ClearCatholicResourceFileAsync(id) : new CatholicResourceFileResult();
                    (result.StatusCode, result.StatusMessage) = cleared.Result > 0 ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ParishMessages.CatholicResourceNotFound);
                    staleFile = cleared.Result > 0 && !string.IsNullOrEmpty(cleared.PreviousStoredFileName) ? cleared.PreviousStoredFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteCatholicResourceFileFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.ResourceFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.ResourceFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
