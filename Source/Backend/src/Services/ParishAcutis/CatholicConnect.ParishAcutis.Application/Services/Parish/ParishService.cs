namespace CatholicConnect.ParishAcutis.Application.Services.Parish
{
    /// <summary>
    /// Business-logic implementation of IParishService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Acutis parish screens, hashes the administrator password, stores and removes the logo files under the service
    ///   file root, maps the procedure outcomes to messages and logs failures.
    /// </summary>
    public class ParishService(IParishRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILegacySyncService legacySync, ICfrSyncQueueService cfrQueue, ILogger<ParishService> logger): IParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the main parishes of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish list (server-side paging, search, sort and diocese filter).
        /// Request Flow: ParishController.GetParishes() -> ParishService.GetParishListAsync() -> IParishRepository.GetParishListAsync().
        /// Validation Details: ParishQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and filter on as given (the validator owns the limits); no password or hash is ever returned.
        /// Repository Interaction: Calls IParishRepository.GetParishListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetParishListAsync(ParishQueryDTO query)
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
                    result.ResultData = await repository.GetParishListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetParishesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one parish with its administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish edit form.
        /// Request Flow: ParishController.GetParish() -> ParishService.GetParishByIdAsync() -> IParishRepository.GetParishByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted or unknown parish (or a mission parish) answers NotFound with "No Record Found."; no password or hash is returned.
        /// Repository Interaction: Calls IParishRepository.GetParishByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs containing the parish.</returns>
        public async Task<ResultArgs> GetParishByIdAsync(int id)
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
                    var parish = await repository.GetParishByIdAsync(id);
                    result.StatusCode = parish is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = parish is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = parish;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetParishFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese, country, state, pastor and clergy selects of the parish form.
        /// Request Flow: ParishController.GetParishOptions() -> ParishService.GetParishOptionsAsync() -> IParishRepository.GetParishOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Returns the bounded lists whole; the pastors and clergy are those of the chosen diocese.
        /// Repository Interaction: Calls IParishRepository.GetParishOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="dioceseId">The diocese whose pastors and clergy are listed, or null for none.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetParishOptionsAsync(int? dioceseId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (dioceseId is <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    result.ResultData = await repository.GetParishOptionsAsync(dioceseId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetParishOptionsFailed, dioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the accounts of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish Users list (server-side paging, search and sort, no password).
        /// Request Flow: ParishController.GetParishUsers() -> ParishService.GetParishUsersAsync() -> IParishRepository.GetParishUsersAsync().
        /// Validation Details: ParishUserQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A deleted or unknown parish answers NotFound with "No Record Found."; no password or hash is ever returned.
        /// Repository Interaction: Calls IParishRepository.GetParishUsersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The parish, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetParishUsersAsync(ParishUserQueryDTO query)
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
                    var page = await repository.GetParishUsersAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetParishUsersFailed, query.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the logo of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the parish form and list.
        /// Request Flow: ParishController.GetLogo() -> ParishService.GetParishLogoAsync() -> IParishRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a parish without a logo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IParishRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs containing the file bytes and media type.</returns>
        public async Task<ResultArgs> GetParishLogoAsync(int id)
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
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.LogoFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.ParishLogoFileMissing, id);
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
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetParishLogoFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish with its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ParishController.SaveParish() -> ParishService.AddParishAsync() -> IParishRepository.AddParishAsync().
        /// Validation Details: ParishDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the administrator password to the procedure, which encrypts it in SQL Server, stores the logo under a server-chosen name, and maps the
        /// procedure outcome: Created with the new id and "Saved Successfully.", Conflict for a used code, parish e-mail or administrator e-mail,
        /// UnprocessableEntity for a diocese, country, state or clergy that is not valid; the logo of a failed save is removed.
        /// Repository Interaction: Calls IParishRepository.AddParishAsync(); after a save, ICfrSyncQueueService.QueueParishAfterSaveAsync() (the parish and its administrator are pushed to CFR in the background; a failure is logged and never changes this answer) and ILegacySyncService.QueueAsync(LegacySyncKind.Parish) (owner decisions O16 and O17: the same diocese or parish is created, updated or deleted in the legacy school system; a legacy failure is logged and never changes this answer).
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new parish and its administrator.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddParishAsync(ParishDTO input)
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
                        logoName = await fileHandler.SaveFileAsAsync(input.Logo, ParishFilePaths.LogoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Logo.FileName).ToLowerInvariant()}");
                    }

                    var saved = await repository.AddParishAsync(input, input.Password, logoName);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ParishSaveStatus)saved.Result switch
                    {
                        ParishSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishAcutisMessages.ParishCodeExists),
                        ParishSaveStatus.EmailExists => (ErrorCodes.Conflict, ParishAcutisMessages.ParishEmailExists),
                        ParishSaveStatus.AdminEmailExists => (ErrorCodes.Conflict, ParishAcutisMessages.UserEmailExists),
                        ParishSaveStatus.InvalidDiocese => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.ParishDioceseInvalid),
                        ParishSaveStatus.InvalidCountry => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid),
                        ParishSaveStatus.InvalidState => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry),
                        ParishSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateRequired),
                        ParishSaveStatus.InvalidClergy => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.ParishClergyInvalid),
                        ParishSaveStatus.AdminPasswordRequired or ParishSaveStatus.HasMissionParishes or ParishSaveStatus.HasClergy or ParishSaveStatus.HasUsers or ParishSaveStatus.HasRecords or ParishSaveStatus.NotFound or ParishSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    staleFile = saved.Result > 0 ? null : logoName;
                    if (saved.Result > 0)
                    {
                        _ = await legacySync.QueueAsync(LegacySyncKind.Parish, saved.Result);
                        _ = await cfrQueue.QueueParishAfterSaveAsync(saved.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SaveParishFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = logoName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.LogoFolder, staleFile));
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
        /// Updates a parish and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ParishController.UpdateParish() -> ParishService.UpdateParishAsync() -> IParishRepository.UpdateParishAsync().
        /// Validation Details: ParishUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Hashes a new administrator password only when one was typed (an empty password leaves it unchanged), stores a new logo under a
        /// server-chosen name and removes the replaced or removed file after the update; maps the outcome: Success with "Updated Successfully.", NotFound,
        /// Conflict for a used code, parish e-mail or administrator e-mail, UnprocessableEntity for an invalid country or state or a missing password for a
        /// parish without an administrator account; the new logo of a failed update is removed.
        /// Repository Interaction: Calls IParishRepository.UpdateParishAsync(); after an update, ICfrSyncQueueService.QueueParishAfterSaveAsync() (the parish, its missions and the users of both are pushed to CFR in the background; a failure is logged and never changes this answer) and ILegacySyncService.QueueAsync(LegacySyncKind.Parish) (the legacy parish is updated, or created for a parish that is not linked yet) (owner decisions O16 and O17: the same diocese or parish is created, updated or deleted in the legacy school system; a legacy failure is logged and never changes this answer).
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateParishAsync(ParishUpdateDTO input)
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
                        logoName = await fileHandler.SaveFileAsAsync(input.Logo, ParishFilePaths.LogoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Logo.FileName).ToLowerInvariant()}");
                    }

                    var saved = await repository.UpdateParishAsync(input, string.IsNullOrEmpty(input.Password) ? null : input.Password, logoName);
                    (result.StatusCode, result.StatusMessage) = (ParishSaveStatus)saved.Result switch
                    {
                        ParishSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ParishSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishAcutisMessages.ParishCodeExists),
                        ParishSaveStatus.EmailExists => (ErrorCodes.Conflict, ParishAcutisMessages.ParishEmailExists),
                        ParishSaveStatus.AdminEmailExists => (ErrorCodes.Conflict, ParishAcutisMessages.UserEmailExists),
                        ParishSaveStatus.InvalidCountry => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid),
                        ParishSaveStatus.InvalidState => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry),
                        ParishSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateRequired),
                        ParishSaveStatus.AdminPasswordRequired => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.ParishAdminPasswordRequired),
                        ParishSaveStatus.InvalidDiocese or ParishSaveStatus.InvalidClergy or ParishSaveStatus.HasMissionParishes or ParishSaveStatus.HasClergy or ParishSaveStatus.HasUsers or ParishSaveStatus.HasRecords => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    staleFile = (ParishSaveStatus)saved.Result == ParishSaveStatus.Done ? saved.PreviousLogoFileName : logoName;
                    if ((ParishSaveStatus)saved.Result == ParishSaveStatus.Done)
                    {
                        _ = await legacySync.QueueAsync(LegacySyncKind.Parish, input.Id);
                        _ = await cfrQueue.QueueParishAfterSaveAsync(input.Id);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.UpdateParishFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = logoName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.LogoFolder, staleFile));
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
        /// Deletes (soft delete) a parish and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ParishController.DeleteParish() -> ParishService.DeleteParishAsync() -> IParishRepository.DeleteParishAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Answers the truth: Success with "Deleted Successfully." when deleted (only the parish and its administrator), NotFound when there
        /// is no such parish, Conflict while it still has mission parishes, a pastor or clergy, other users, or families or members; the logo file of a deleted parish is removed.
        /// Repository Interaction: Calls IParishRepository.DeleteParishAsync(); after a delete, ILegacySyncService.QueueAsync(LegacySyncKind.ParishDelete) (owner decision O16: the same diocese or parish is created or deleted in the legacy school system; a legacy failure is logged and never changes this answer).
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteParishAsync(int id)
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
                    var deleted = await repository.DeleteParishAsync(id);
                    (result.StatusCode, result.StatusMessage) = (ParishSaveStatus)deleted.Result switch
                    {
                        ParishSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ParishSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishSaveStatus.HasMissionParishes => (ErrorCodes.Conflict, ParishAcutisMessages.ParishHasMissionParishes),
                        ParishSaveStatus.HasClergy => (ErrorCodes.Conflict, ParishAcutisMessages.ParishHasClergy),
                        ParishSaveStatus.HasUsers => (ErrorCodes.Conflict, ParishAcutisMessages.ParishHasUsers),
                        ParishSaveStatus.HasRecords => (ErrorCodes.Conflict, ParishAcutisMessages.ParishHasRecords),
                        ParishSaveStatus.CodeExists or ParishSaveStatus.EmailExists or ParishSaveStatus.AdminEmailExists or ParishSaveStatus.InvalidDiocese or ParishSaveStatus.InvalidCountry or ParishSaveStatus.InvalidState or ParishSaveStatus.StateRequired or ParishSaveStatus.InvalidClergy or ParishSaveStatus.AdminPasswordRequired => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (ParishSaveStatus)deleted.Result == ParishSaveStatus.Done ? deleted.PreviousLogoFileName : null;
                    if ((ParishSaveStatus)deleted.Result == ParishSaveStatus.Done)
                    {
                        _ = await legacySync.QueueAsync(LegacySyncKind.ParishDelete, id);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.DeleteParishFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.LogoFolder, staleFile));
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
