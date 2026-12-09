namespace CatholicConnect.Diocese.Application.Services.Parish
{
    /// <summary>
    /// Business-logic implementation of IParishService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the parish screens, hashes the administrator password, maps the procedure results and logs failures.
    /// </summary>
    public class ParishService(IParishRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILegacySyncQueueService legacySyncQueue, ILogger<ParishService> logger): IParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish list and the parish grid of a vicariate.
        /// Request Flow: ParishController.GetParishes() -> ParishService.GetParishListAsync() -> IParishRepository.GetParishListAsync().
        /// Validation Details: ParishQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and the filter on as given.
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
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetParishesFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one parish of the diocese with its mission parishes, administrator and clergy.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish edit form and the parish profile.
        /// Request Flow: ParishController.GetParish() -> ParishService.GetParishByIdAsync() -> IParishRepository.GetParishByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish outside the diocese answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IParishRepository.GetParishByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs containing the parish details.</returns>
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
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetParishFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the lists of the parish form.
        /// Request Flow: ParishController.GetParishOptions() -> ParishService.GetParishOptionsAsync() -> IParishRepository.GetParishOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Empty lists are a normal answer.
        /// Repository Interaction: Calls IParishRepository.GetParishOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetParishOptionsAsync()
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
                    result.ResultData = await repository.GetParishOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetParishOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the logo of a parish of the signed-in user's diocese as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the Edit Parish form; the browser never receives a file path.
        /// Request Flow: ParishController.GetParishLogo() -> ParishService.GetParishLogoAsync() -> IParishRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user; the parish id must be positive.
        /// Business Logic: Reads the file in Parishes/Logos under the service file root only (the folder the Parish portal and Parish Acutis use); a parish outside
        /// the diocese, a parish without a logo, or a missing file (logged as a warning) answers NotFound.
        /// Repository Interaction: Calls IParishRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetParishLogoAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || id <= 0)
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : DioceseMessages.ParishIdRequired;
                }
                else
                {
                    string? name = (await repository.GetLogoFileNameAsync(id))?.LogoFileName;
                    byte[]? content = name is null ? null : await fileHandler.GetFileAsync(DioceseFilePaths.ParishLogoFolder, name);
                    if (name is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DioceseLogMessages.ParishLogoMissing, name, id);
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
                AppLogger.LogError(logger, ex, DioceseLogMessages.ParishLogoFailed, id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish with its administrator account and clergy.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ParishController.SaveParish() -> ParishService.AddParishAsync() -> IParishRepository.AddParishAsync().
        /// Validation Details: ParishDTOValidator ran before the action (the administrator password is required and strong); the request must carry a user.
        /// Business Logic: History (rich text) is sanitised with ConversionHelper.ToSafeRichText before the save (null when no text is left). Passes the administrator password to the procedure, which encrypts it in SQL Server (never returned). A positive
        /// result is the new id (Created, "Saved Successfully."); duplicates are Conflict; a missing code, an invalid vicariate, state, pastor or
        /// clergy is UnprocessableEntity, each with its message.
        /// Repository Interaction: Calls IParishRepository.AddParishAsync(); after a save, ILegacySyncQueueService.EnqueueAsync(LegacySyncKind.Parish) (owner decisions O16 to O18: the background worker creates the parish in the legacy school system; queueing never changes this answer).
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new parish.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddParishAsync(ParishDTO input)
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
                    input.History = ConversionHelper.ToSafeRichText(input.History);
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    int saved = await repository.AddParishAsync(input, input.AdminPassword ?? string.Empty);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ParishSaveStatus)saved switch
                    {
                        ParishSaveStatus.CodeExists => (ErrorCodes.Conflict, DioceseMessages.ParishCodeExists),
                        ParishSaveStatus.EmailExists => (ErrorCodes.Conflict, DioceseMessages.ParishEmailExists),
                        ParishSaveStatus.AdminEmailExists => (ErrorCodes.Conflict, DioceseMessages.ParishAdminEmailExists),
                        ParishSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry),
                        ParishSaveStatus.InvalidParent => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishVicariateInvalid),
                        ParishSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishCodeRequired),
                        ParishSaveStatus.InvalidClergy => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishClergyInvalid),
                        ParishSaveStatus.AdminPasswordRequired or ParishSaveStatus.HasMissionParishes or ParishSaveStatus.InCluster or ParishSaveStatus.NotFound or ParishSaveStatus.Done or ParishSaveStatus.HasFamilies or ParishSaveStatus.HasInstitutions => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                    if (saved > 0)
                    {
                        _ = await legacySyncQueue.EnqueueAsync(LegacySyncKind.Parish, saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveParishFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a parish of the diocese; its administrator account is kept as it is.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ParishController.UpdateParish() -> ParishService.UpdateParishAsync() -> IParishRepository.UpdateParishAsync().
        /// Validation Details: ParishUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: History (rich text) is sanitised with ConversionHelper.ToSafeRichText before the save (null when no text is left). The edit form carries no administrator account (owner request 2026-11-26), so the update never changes it. Done is "Updated Successfully.";
        /// NotFound is "No Record Found."; a used parish e-mail is Conflict; an invalid vicariate or state is UnprocessableEntity.
        /// Repository Interaction: Calls IParishRepository.UpdateParishAsync(); after an update, ILegacySyncQueueService.EnqueueAsync(LegacySyncKind.Parish) (owner decisions O16 to O18: the background worker updates the legacy parish, or creates it when not linked yet; queueing never changes this answer).
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateParishAsync(ParishUpdateDTO input)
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
                    input.History = ConversionHelper.ToSafeRichText(input.History);
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    var status = await repository.UpdateParishAsync(input);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        ParishSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ParishSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishSaveStatus.EmailExists => (ErrorCodes.Conflict, DioceseMessages.ParishEmailExists),
                        ParishSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry),
                        ParishSaveStatus.InvalidParent => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishVicariateInvalid),
                        ParishSaveStatus.CodeExists or ParishSaveStatus.CodeRequired or ParishSaveStatus.InvalidClergy or ParishSaveStatus.HasMissionParishes or ParishSaveStatus.InCluster or ParishSaveStatus.HasFamilies or ParishSaveStatus.HasInstitutions or ParishSaveStatus.AdminEmailExists or ParishSaveStatus.AdminPasswordRequired => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if (status == ParishSaveStatus.Done)
                    {
                        _ = await legacySyncQueue.EnqueueAsync(LegacySyncKind.Parish, input.Id);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateParishFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the logo of a parish of the signed-in user's diocese, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the Add and Edit Parish form, sent after the parish is saved.
        /// Request Flow: ParishController.SaveParishLogo() -> ParishService.SaveParishLogoAsync() -> IFileHandlerService.SaveFileAsAsync() and IParishRepository.SetLogoFileNameAsync().
        /// Validation Details: ParishLogoDTOValidator ran before the action (PNG or JPEG by signature and extension, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in Parishes/Logos before the save (the one logo of the parish, dbo.Parish.LogoFileName, shown
        /// by the Parish portal and on its certificates), then removes the replaced file, or the new file when the parish is not found or the save failed.
        /// Repository Interaction: Calls IParishRepository.SetLogoFileNameAsync().
        /// Response Details: Success with "Logo Uploaded Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The parish and the logo image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveParishLogoAsync(ParishLogoDTO input)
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
                    storedName = await fileHandler.SaveFileAsAsync(input.Image, DioceseFilePaths.ParishLogoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                    var saved = await repository.SetLogoFileNameAsync(input.Id, storedName);
                    bool done = saved.Result == (int)ParishSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? DioceseMessages.ParishLogoUploaded : ErrorMessages.NoRecordFound;
                    staleFile = done ? saved.PreviousFileName : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.ParishLogoFailed, input.Id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.ParishLogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.ParishLogoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a parish of the diocese (soft delete) and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ParishController.DeleteParish() -> ParishService.DeleteParishAsync() -> IParishRepository.DeleteParishAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found."; a parish with mission parishes is Conflict with
        /// "This Parish Has Mission Parishes And Cannot Be Deleted.".
        /// Repository Interaction: Calls IParishRepository.DeleteParishAsync(); after a delete, ILegacySyncQueueService.EnqueueAsync(LegacySyncKind.ParishDelete) (owner decisions O16 to O18: the background worker soft-deletes the legacy parish; queueing never changes this answer).
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteParishAsync(int id)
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
                    var status = await repository.DeleteParishAsync(id);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        ParishSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ParishSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishSaveStatus.HasFamilies => (ErrorCodes.Conflict, DioceseMessages.ParishHasFamilies),
                        ParishSaveStatus.HasInstitutions => (ErrorCodes.Conflict, DioceseMessages.ParishHasInstitutions),
                        ParishSaveStatus.HasMissionParishes => (ErrorCodes.Conflict, DioceseMessages.ParishHasMissionParishes),
                        ParishSaveStatus.InCluster => (ErrorCodes.Conflict, DioceseMessages.ParishInCluster),
                        ParishSaveStatus.CodeExists or ParishSaveStatus.EmailExists or ParishSaveStatus.AdminEmailExists or ParishSaveStatus.AdminPasswordRequired or ParishSaveStatus.StateNotInCountry or ParishSaveStatus.InvalidParent or ParishSaveStatus.CodeRequired or ParishSaveStatus.InvalidClergy => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    if (status == ParishSaveStatus.Done)
                    {
                        _ = await legacySyncQueue.EnqueueAsync(LegacySyncKind.ParishDelete, id);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteParishFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the logo of a parish of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Logo button of the Edit Parish form.
        /// Request Flow: ParishController.DeleteParishLogo() -> ParishService.DeleteParishLogoAsync() -> IParishRepository.ClearLogoFileNameAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user; the parish id must be positive.
        /// Business Logic: Clears the logo name and removes the file; a parish outside the diocese, or one without a logo, answers NotFound.
        /// Repository Interaction: Calls IParishRepository.ClearLogoFileNameAsync().
        /// Response Details: Success with "Logo Removed Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteParishLogoAsync(int id)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || id <= 0)
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : DioceseMessages.ParishIdRequired;
                }
                else
                {
                    var removed = await repository.ClearLogoFileNameAsync(id);
                    bool done = removed.Result == (int)ParishSaveStatus.Done && removed.PreviousFileName is not null;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? DioceseMessages.ParishLogoRemoved : ErrorMessages.NoRecordFound;
                    staleFile = done ? removed.PreviousFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.ParishLogoFailed, id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.ParishLogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.ParishLogoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
