namespace CatholicConnect.ParishAcutis.Application.Services.Congregation
{
    /// <summary>
    /// Business-logic implementation of ICongregationService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Congregations screens, stores and removes the logo files under the service file root (Congregations/Logos), maps the
    ///   procedure outcomes to the catalog messages and logs failures.
    /// </summary>
    public class CongregationService(ICongregationRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<CongregationService> logger): ICongregationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the congregation master.
        /// </summary>
        /// <remarks>
        /// Purpose: The Congregations list (server-side paging, search, sort, type, right and active filters).
        /// Request Flow: CongregationController.GetCongregations() -> ICongregationService.GetCongregationListAsync() -> ICongregationRepository.GetCongregationListAsync().
        /// Validation Details: CongregationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given (the validator owns the limits).
        /// Repository Interaction: Calls ICongregationRepository.GetCongregationListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCongregationListAsync(CongregationQueryDTO query)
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
                    result.ResultData = await repository.GetCongregationListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCongregationsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the congregation form.
        /// Request Flow: CongregationController.GetCongregation() -> ICongregationService.GetCongregationByIdAsync() -> ICongregationRepository.GetCongregationByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted or unknown congregation answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ICongregationRepository.GetCongregationByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>ResultArgs containing the congregation.</returns>
        public async Task<ResultArgs> GetCongregationByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var congregation = await repository.GetCongregationByIdAsync(id);
                    result.StatusCode = congregation is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = congregation is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = congregation;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCongregationFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the matching active congregations and the live dioceses.
        /// </summary>
        /// <remarks>
        /// Purpose: The Link To Existing picker of the review page and the home diocese select of the form.
        /// Request Flow: CongregationController.GetCongregationOptions() -> ICongregationService.GetCongregationOptionsAsync() -> ICongregationRepository.GetCongregationOptionsAsync().
        /// Validation Details: CongregationOptionQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: At most PageSize congregations by name prefix; never the whole master.
        /// Repository Interaction: Calls ICongregationRepository.GetCongregationOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The type, the search text and the page size.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetCongregationOptionsAsync(CongregationOptionQueryDTO query)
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
                    result.ResultData = await repository.GetCongregationOptionsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCongregationOptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the logo of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the congregation form.
        /// Request Flow: CongregationController.GetCongregationLogo() -> ICongregationService.GetCongregationLogoAsync() -> ICongregationRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a congregation without a logo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls ICongregationRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>ResultArgs containing the file bytes and media type.</returns>
        public async Task<ResultArgs> GetCongregationLogoAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    string? fileName = await repository.GetLogoFileNameAsync(id);
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(CongregationFilePaths.LogoFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.CongregationLogoFileMissing, id);
                    }

                    if (fileName is null || content is null)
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
                            ContentType = string.Equals(Path.GetExtension(fileName), UserLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? UserFilePaths.PngContentType : UserFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.CongregationLogoFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a congregation to the master.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: CongregationController.SaveCongregation() -> ICongregationService.AddCongregationAsync() -> ICongregationRepository.AddCongregationAsync().
        /// Validation Details: CongregationDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", Conflict for a name used in the type, UnprocessableEntity for a home
        /// diocese or country that is not valid.
        /// Repository Interaction: Calls ICongregationRepository.AddCongregationAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new congregation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddCongregationAsync(CongregationDTO input)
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
                    var saved = await repository.AddCongregationAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (CongregationSaveStatus)saved.Result switch
                    {
                        CongregationSaveStatus.NameExists => (ErrorCodes.Conflict, ParishAcutisMessages.CongregationNameExists),
                        CongregationSaveStatus.InvalidHomeDiocese => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.HomeDioceseInvalid),
                        CongregationSaveStatus.InvalidCountry => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid),
                        CongregationSaveStatus.TypeLocked or CongregationSaveStatus.InUse or CongregationSaveStatus.NotFound or CongregationSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SaveCongregationFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a congregation of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: CongregationController.UpdateCongregation() -> ICongregationService.UpdateCongregationAsync() -> ICongregationRepository.UpdateCongregationAsync().
        /// Validation Details: CongregationUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the outcome: Success with "Updated Successfully.", NotFound, Conflict for a used name or a type change while present in a diocese,
        /// UnprocessableEntity for a home diocese or country that is not valid.
        /// Repository Interaction: Calls ICongregationRepository.UpdateCongregationAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateCongregationAsync(CongregationUpdateDTO input)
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
                    var saved = await repository.UpdateCongregationAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CongregationSaveStatus)saved.Result switch
                    {
                        CongregationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CongregationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CongregationSaveStatus.NameExists => (ErrorCodes.Conflict, ParishAcutisMessages.CongregationNameExists),
                        CongregationSaveStatus.TypeLocked => (ErrorCodes.Conflict, ParishAcutisMessages.CongregationTypeLocked),
                        CongregationSaveStatus.InvalidHomeDiocese => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.HomeDioceseInvalid),
                        CongregationSaveStatus.InvalidCountry => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid),
                        CongregationSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.UpdateCongregationFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores an uploaded logo and records it for the congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the form.
        /// Request Flow: CongregationController.SaveCongregationLogo() -> ICongregationService.SaveCongregationLogoAsync() -> IFileHandlerService.SaveFileAsAsync() and ICongregationRepository.SetLogoAsync().
        /// Validation Details: CongregationLogoDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name, records it and removes the file it replaces; the new file of a failed save is removed.
        /// Repository Interaction: Calls ICongregationRepository.SetLogoAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest without a file; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The congregation and the uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveCongregationLogoAsync(CongregationLogoDTO input)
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
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : ParishAcutisMessages.LogoRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.Image, CongregationFilePaths.LogoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                    var saved = await repository.SetLogoAsync(input.Id, storedName);
                    bool done = (CongregationSaveStatus)saved.Result == CongregationSaveStatus.Done;
                    (result.StatusCode, result.StatusMessage) = done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                    staleFile = done ? saved.PreviousLogoFileName : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.CongregationLogoFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(CongregationFilePaths.LogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishAcutisLogMessages.LogoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a congregation of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: CongregationController.DeleteCongregation() -> ICongregationService.DeleteCongregationAsync() -> ICongregationRepository.DeleteCongregationAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Deleted Successfully." and the logo file removed; NotFound; Conflict while a diocese or a province uses it.
        /// Repository Interaction: Calls ICongregationRepository.DeleteCongregationAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteCongregationAsync(int id)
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
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var deleted = await repository.DeleteCongregationAsync(id);
                    (result.StatusCode, result.StatusMessage) = (CongregationSaveStatus)deleted.Result switch
                    {
                        CongregationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        CongregationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CongregationSaveStatus.InUse => (ErrorCodes.Conflict, ParishAcutisMessages.CongregationInUse),
                        CongregationSaveStatus.NameExists or CongregationSaveStatus.InvalidHomeDiocese or CongregationSaveStatus.InvalidCountry or CongregationSaveStatus.TypeLocked => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (CongregationSaveStatus)deleted.Result == CongregationSaveStatus.Done ? deleted.PreviousLogoFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.DeleteCongregationFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(CongregationFilePaths.LogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishAcutisLogMessages.LogoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Removes the logo of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo removal of the form.
        /// Request Flow: CongregationController.DeleteCongregationLogo() -> ICongregationService.DeleteCongregationLogoAsync() -> ICongregationRepository.ClearLogoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the recorded name and removes the file; a congregation without a logo answers NotFound.
        /// Repository Interaction: Calls ICongregationRepository.ClearLogoAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteCongregationLogoAsync(int id)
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
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var cleared = await repository.ClearLogoAsync(id);
                    bool removed = (CongregationSaveStatus)cleared.Result == CongregationSaveStatus.Done && cleared.PreviousLogoFileName is not null;
                    (result.StatusCode, result.StatusMessage) = removed ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                    staleFile = removed ? cleared.PreviousLogoFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.CongregationLogoFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(CongregationFilePaths.LogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishAcutisLogMessages.LogoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
