namespace CatholicConnect.ParishAcutis.Application.Services.Diocese
{
    /// <summary>
    /// Business-logic implementation of IDioceseService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Acutis diocese screens, hashes the administrator password, stores and removes the logo files under the
    ///   service file root, maps the procedure outcomes to messages and logs failures.
    /// </summary>
    public class DioceseService(IDioceseRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILegacySyncService legacySync, ILogger<DioceseService> logger): IDioceseService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the dioceses.
        /// </summary>
        /// <remarks>
        /// Purpose: The diocese list (server-side paging, search, sort and closed filter).
        /// Request Flow: DioceseController.GetDioceses() -> DioceseService.GetDioceseListAsync() -> IDioceseRepository.GetDioceseListAsync().
        /// Validation Details: DioceseQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and filter on as given (the validator owns the limits); no password or hash is ever returned.
        /// Repository Interaction: Calls IDioceseRepository.GetDioceseListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDioceseListAsync(DioceseQueryDTO query)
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
                    result.ResultData = await repository.GetDioceseListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetDiocesesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one diocese with its administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese edit form.
        /// Request Flow: DioceseController.GetDiocese() -> DioceseService.GetDioceseByIdAsync() -> IDioceseRepository.GetDioceseByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted or unknown diocese answers NotFound with "No Record Found."; no password or hash is returned.
        /// Repository Interaction: Calls IDioceseRepository.GetDioceseByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>ResultArgs containing the diocese.</returns>
        public async Task<ResultArgs> GetDioceseByIdAsync(int id)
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
                    var diocese = await repository.GetDioceseByIdAsync(id);
                    result.StatusCode = diocese is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = diocese is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = diocese;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetDioceseFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the country and state lists of the diocese form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country and state selects of the diocese form.
        /// Request Flow: DioceseController.GetDioceseOptions() -> DioceseService.GetDioceseOptionsAsync() -> IDioceseRepository.GetDioceseOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Returns the bounded lists whole.
        /// Repository Interaction: Calls IDioceseRepository.GetDioceseOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetDioceseOptionsAsync()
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
                    result.ResultData = await repository.GetDioceseOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetDioceseOptionsFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the portal users of a diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Diocese Users list (server-side paging, search and sort, no password).
        /// Request Flow: DioceseController.GetDioceseUsers() -> DioceseService.GetDioceseUsersAsync() -> IDioceseRepository.GetDioceseUsersAsync().
        /// Validation Details: DioceseUserQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A deleted or unknown diocese answers NotFound with "No Record Found."; no password or hash is ever returned.
        /// Repository Interaction: Calls IDioceseRepository.GetDioceseUsersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The diocese, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDioceseUsersAsync(DioceseUserQueryDTO query)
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
                    var page = await repository.GetDioceseUsersAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetDioceseUsersFailed, query.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the logo of a diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the diocese form and list.
        /// Request Flow: DioceseController.GetLogo() -> DioceseService.GetDioceseLogoAsync() -> IDioceseRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a diocese without a logo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IDioceseRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>ResultArgs containing the file bytes and media type.</returns>
        public async Task<ResultArgs> GetDioceseLogoAsync(int id)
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
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(DioceseFilePaths.LogoFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.LogoFileMissing, id);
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
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetLogoFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a diocese with its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: DioceseController.SaveDiocese() -> DioceseService.AddDioceseAsync() -> IDioceseRepository.AddDioceseAsync().
        /// Validation Details: DioceseDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the administrator password to the procedure, which encrypts it in SQL Server, stores the logo under a server-chosen name, and maps the
        /// procedure outcome: Created with the new id and "Saved Successfully.", Conflict for a used code, name or administrator e-mail,
        /// UnprocessableEntity for a country or state that is not valid; the logo of a failed save is removed.
        /// Repository Interaction: Calls IDioceseRepository.AddDioceseAsync(); after a save, ILegacySyncService.SyncDioceseAsync() with the typed password (owner decisions O16 and O17: the same diocese or parish is created, updated or deleted in the legacy school system; a legacy failure is logged and never changes this answer).
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new diocese and its administrator.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddDioceseAsync(DioceseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? logoName = null;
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
                    if (input.Logo is { Length: > 0 })
                    {
                        logoName = await fileHandler.SaveFileAsAsync(input.Logo, DioceseFilePaths.LogoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Logo.FileName).ToLowerInvariant()}");
                    }

                    var saved = await repository.AddDioceseAsync(input, input.Password, logoName);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (DioceseSaveStatus)saved.Result switch
                    {
                        DioceseSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishAcutisMessages.DioceseCodeExists),
                        DioceseSaveStatus.NameExists => (ErrorCodes.Conflict, ParishAcutisMessages.DioceseNameExists),
                        DioceseSaveStatus.AdminEmailExists => (ErrorCodes.Conflict, ParishAcutisMessages.UserEmailExists),
                        DioceseSaveStatus.InvalidCountry => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid),
                        DioceseSaveStatus.InvalidState => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry),
                        DioceseSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateRequired),
                        DioceseSaveStatus.NotFound or DioceseSaveStatus.Done or DioceseSaveStatus.InUse or DioceseSaveStatus.AdminPasswordRequired => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    if (saved.Result > 0)
                    {
                        _ = await legacySync.SyncDioceseAsync(saved.Result, input.Password);
                    }

                    staleFile = saved.Result > 0 ? null : logoName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SaveDioceseFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = logoName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.LogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishAcutisLogMessages.LogoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a diocese and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: DioceseController.UpdateDiocese() -> DioceseService.UpdateDioceseAsync() -> IDioceseRepository.UpdateDioceseAsync().
        /// Validation Details: DioceseUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Hashes a new administrator password only when one was typed (an empty password leaves it unchanged), stores a new logo under a
        /// server-chosen name and removes the replaced or removed file after the update; maps the outcome: Success with "Updated Successfully.", NotFound,
        /// Conflict for a used code, name or administrator e-mail, UnprocessableEntity for an invalid country or state or a missing password for a diocese
        /// without an administrator account; the new logo of a failed update is removed.
        /// Repository Interaction: Calls IDioceseRepository.UpdateDioceseAsync(); after an update, ILegacySyncService.SyncDioceseAsync() (the legacy diocese is updated, or created for a diocese that is not linked yet) (owner decisions O16 and O17: the same diocese or parish is created, updated or deleted in the legacy school system; a legacy failure is logged and never changes this answer).
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateDioceseAsync(DioceseUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? logoName = null;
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
                    if (input.Logo is { Length: > 0 })
                    {
                        logoName = await fileHandler.SaveFileAsAsync(input.Logo, DioceseFilePaths.LogoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Logo.FileName).ToLowerInvariant()}");
                    }

                    var saved = await repository.UpdateDioceseAsync(input, string.IsNullOrEmpty(input.Password) ? null : input.Password, logoName);
                    (result.StatusCode, result.StatusMessage) = (DioceseSaveStatus)saved.Result switch
                    {
                        DioceseSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        DioceseSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishAcutisMessages.DioceseCodeExists),
                        DioceseSaveStatus.NameExists => (ErrorCodes.Conflict, ParishAcutisMessages.DioceseNameExists),
                        DioceseSaveStatus.AdminEmailExists => (ErrorCodes.Conflict, ParishAcutisMessages.UserEmailExists),
                        DioceseSaveStatus.InvalidCountry => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid),
                        DioceseSaveStatus.InvalidState => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry),
                        DioceseSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateRequired),
                        DioceseSaveStatus.AdminPasswordRequired => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.DioceseAdminPasswordRequired),
                        DioceseSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    staleFile = (DioceseSaveStatus)saved.Result == DioceseSaveStatus.Done ? saved.PreviousLogoFileName : logoName;
                    if ((DioceseSaveStatus)saved.Result == DioceseSaveStatus.Done)
                    {
                        _ = await legacySync.SyncDioceseAsync(input.Id, input.Password);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.UpdateDioceseFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = logoName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.LogoFolder, staleFile));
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
        /// Deletes (soft delete) a diocese and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: DioceseController.DeleteDiocese() -> DioceseService.DeleteDioceseAsync() -> IDioceseRepository.DeleteDioceseAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Answers the truth: Success with "Deleted Successfully." when deleted (only the diocese and its administrator), NotFound when
        /// there is no such diocese, Conflict while it still has parishes, vicariates, mission parishes or other users; the logo file of a deleted diocese is removed.
        /// Repository Interaction: Calls IDioceseRepository.DeleteDioceseAsync(); after a delete, ILegacySyncService.QueueAsync(LegacySyncKind.DioceseDelete) (owner decision O16: the same diocese or parish is created or deleted in the legacy school system; a legacy failure is logged and never changes this answer).
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteDioceseAsync(int id)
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
                    var deleted = await repository.DeleteDioceseAsync(id);
                    (result.StatusCode, result.StatusMessage) = (DioceseSaveStatus)deleted.Result switch
                    {
                        DioceseSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        DioceseSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseSaveStatus.InUse => (ErrorCodes.Conflict, ParishAcutisMessages.DioceseInUse),
                        DioceseSaveStatus.CodeExists or DioceseSaveStatus.NameExists or DioceseSaveStatus.AdminEmailExists or DioceseSaveStatus.InvalidCountry or DioceseSaveStatus.InvalidState or DioceseSaveStatus.StateRequired or DioceseSaveStatus.AdminPasswordRequired => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (DioceseSaveStatus)deleted.Result == DioceseSaveStatus.Done ? deleted.PreviousLogoFileName : null;
                    if ((DioceseSaveStatus)deleted.Result == DioceseSaveStatus.Done)
                    {
                        _ = await legacySync.QueueAsync(LegacySyncKind.DioceseDelete, id);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.DeleteDioceseFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.LogoFolder, staleFile));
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
