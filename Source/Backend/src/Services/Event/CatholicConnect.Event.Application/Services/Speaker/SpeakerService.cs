namespace CatholicConnect.Event.Application.Services.Speaker
{
    /// <summary>
    /// Business-logic implementation of ISpeakerService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Speakers page, maps the typed procedure outcomes to catalog messages and explicit status codes, stores and removes the
    ///   logo files under the service file root with server-chosen names (the row is written first, the file second) and logs failures; the parish and the user are
    ///   the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class SpeakerService(ISpeakerRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<SpeakerService> logger): ISpeakerService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the speakers of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Speakers page.
        /// Request Flow: SpeakerController.GetSpeakers() -> SpeakerService.GetSpeakerListAsync() -> ISpeakerRepository.GetSpeakerListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ISpeakerRepository.GetSpeakerListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSpeakerListAsync(EventContentQueryDTO query)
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
                    var page = await repository.GetSpeakerListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSpeakersFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one speaker of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: SpeakerController.GetSpeakerById() -> SpeakerService.GetSpeakerByIdAsync() -> ISpeakerRepository.GetSpeakerByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A speaker of another event or parish, or a deleted one, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ISpeakerRepository.GetSpeakerByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the speaker; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>ResultArgs containing the speaker.</returns>
        public async Task<ResultArgs> GetSpeakerByIdAsync(int eventId, int id)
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
                    var row = await repository.GetSpeakerByIdAsync(eventId, id);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSpeakerByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the active users of the parish that can be chosen as speakers.
        /// </summary>
        /// <remarks>
        /// Purpose: The existing-users picker of the speaker form.
        /// Request Flow: SpeakerController.GetExistingUsers() -> SpeakerService.GetExistingUserListAsync() -> ISpeakerRepository.GetExistingUserListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the values on; every row says whether the user is already a speaker of the event.
        /// Repository Interaction: Calls ISpeakerRepository.GetExistingUserListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging and search values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetExistingUserListAsync(EventContentQueryDTO query)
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
                    result.ResultData = await repository.GetExistingUserListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetExistingUsersFailed, query.EventId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the logo of a speaker as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on a speaker card and the edit form; the browser never receives a path.
        /// Request Flow: SpeakerController.GetSpeakerLogo() -> SpeakerService.GetSpeakerLogoAsync() -> ISpeakerRepository.GetSpeakerLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads under the service file root only (EventFilePaths.SpeakerLogoFolder); no logo, another event or parish, or a missing file answers NotFound.
        /// Repository Interaction: Calls ISpeakerRepository.GetSpeakerLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png, image/jpeg or image/gif); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetSpeakerLogoAsync(int eventId, int id)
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
                    var found = await repository.GetSpeakerLogoFileNameAsync(eventId, id);
                    byte[]? content = found.FileName is null ? null : await fileHandler.GetFileAsync(EventFilePaths.SpeakerLogoFolder, found.FileName);
                    if (found.FileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, EventLogMessages.EventFileMissing, found.FileName, eventId);
                    }

                    if (found.FileName is null || content is null)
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
                            ContentType = string.Equals(Path.GetExtension(found.FileName), EventLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? EventFilePaths.PngContentType : string.Equals(Path.GetExtension(found.FileName), EventLimits.GifExtension, StringComparison.OrdinalIgnoreCase) ? EventFilePaths.GifContentType : EventFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSpeakerLogoFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a speaker to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: SpeakerController.SaveSpeaker() -> SpeakerService.AddSpeakerAsync() -> ISpeakerRepository.AddSpeakerAsync().
        /// Validation Details: SpeakerDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", NotFound for an event that is not of the parish, Conflict for a
        /// duplicate e-mail or user, a Completed event or a switched-off module, UnprocessableEntity for a user who is not an active user of the parish.
        /// Repository Interaction: Calls ISpeakerRepository.AddSpeakerAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The speaker.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddSpeakerAsync(int eventId, SpeakerDTO input)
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
                    var saved = await repository.AddSpeakerAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ContentSaveStatus)saved.Result switch
                    {
                        ContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ContentSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.SpeakerExists),
                        ContentSaveStatus.UserInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.SpeakerUserNotValid),
                        ContentSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        ContentSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.SpeakersDisabled),
                        ContentSaveStatus.PhotoLimit or ContentSaveStatus.Done or ContentSaveStatus.LookupInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveSpeakerFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Uploads the logo of a speaker, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo field of the speaker form.
        /// Request Flow: SpeakerController.UploadSpeakerLogo() -> SpeakerService.UploadSpeakerLogoAsync() -> ISpeakerRepository.SetSpeakerLogoAsync() and IFileHandlerService.SaveFileAsAsync().
        /// Validation Details: EventLogoDTOValidator ran before the action (type, signature, size); the request must carry a user.
        /// Business Logic: The row is written first and the file saved second under a server-chosen name in EventFilePaths.SpeakerLogoFolder; a failed save restores the
        /// previous logo; the previous file is removed after a success (a failed removal is logged, not shown).
        /// Repository Interaction: Calls ISpeakerRepository.SetSpeakerLogoAsync().
        /// Response Details: Success with "Saved Successfully."; BadRequest; UnAuthorized; NotFound; Conflict for a Completed event or a switched-off module; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadSpeakerLogoAsync(int eventId, int id, EventLogoDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (input.File is not { Length: > 0 })
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = EventMessages.EventLogoRequired;
                }
                else
                {
                    string fileName = $"{Guid.NewGuid():N}{Path.GetExtension(input.File.FileName).ToLowerInvariant()}";
                    var set = await repository.SetSpeakerLogoAsync(eventId, id, fileName);
                    (result.StatusCode, result.StatusMessage) = (ContentSaveStatus)set.Result switch
                    {
                        ContentSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        ContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ContentSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        ContentSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.SpeakersDisabled),
                        ContentSaveStatus.Exists or ContentSaveStatus.UserInvalid or ContentSaveStatus.PhotoLimit or ContentSaveStatus.LookupInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if ((ContentSaveStatus)set.Result == ContentSaveStatus.Done)
                    {
                        try
                        {
                            await fileHandler.SaveFileAsAsync(input.File, EventFilePaths.SpeakerLogoFolder, fileName);
                        }
                        catch (Exception)
                        {
                            await repository.SetSpeakerLogoAsync(eventId, id, set.FileName);
                            throw;
                        }

                        staleFile = set.FileName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UploadSpeakerLogoFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.SpeakerLogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, EventLogMessages.EventFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a speaker of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: SpeakerController.UpdateSpeaker() -> SpeakerService.UpdateSpeakerAsync() -> ISpeakerRepository.UpdateSpeakerAsync().
        /// Validation Details: SpeakerDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound for an event or speaker that is not of the parish, Conflict for a
        /// duplicate e-mail or user, a Completed event or a switched-off module, UnprocessableEntity for a user who is not an active user of the parish.
        /// Repository Interaction: Calls ISpeakerRepository.UpdateSpeakerAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="input">The speaker.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateSpeakerAsync(int eventId, int id, SpeakerDTO input)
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
                    var saved = await repository.UpdateSpeakerAsync(eventId, id, input);
                    (result.StatusCode, result.StatusMessage) = (ContentSaveStatus)saved.Result switch
                    {
                        ContentSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ContentSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.SpeakerExists),
                        ContentSaveStatus.UserInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.SpeakerUserNotValid),
                        ContentSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        ContentSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.SpeakersDisabled),
                        ContentSaveStatus.PhotoLimit or ContentSaveStatus.LookupInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateSpeakerFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a speaker of an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a speaker card.
        /// Request Flow: SpeakerController.DeleteSpeaker() -> SpeakerService.DeleteSpeakerAsync() -> ISpeakerRepository.DeleteSpeakerAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted Successfully.", NotFound, Conflict for a Completed event or a switched-off module. The row is
        /// kept flagged deleted and its logo file stays (decision P3-8).
        /// Repository Interaction: Calls ISpeakerRepository.DeleteSpeakerAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSpeakerAsync(int eventId, int id)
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
                    var deleted = await repository.DeleteSpeakerAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (ContentSaveStatus)deleted.Result switch
                    {
                        ContentSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ContentSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        ContentSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.SpeakersDisabled),
                        ContentSaveStatus.Exists or ContentSaveStatus.UserInvalid or ContentSaveStatus.PhotoLimit or ContentSaveStatus.LookupInvalid => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteSpeakerFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the logo of a speaker.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Remove" link of the logo field.
        /// Request Flow: SpeakerController.DeleteSpeakerLogo() -> SpeakerService.DeleteSpeakerLogoAsync() -> ISpeakerRepository.SetSpeakerLogoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is cleared first and the previous file removed second (a failed removal is logged, not shown); a speaker without a logo answers
        /// "Deleted Successfully." as well.
        /// Repository Interaction: Calls ISpeakerRepository.SetSpeakerLogoAsync() with no file name.
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict for a Completed event or a switched-off module; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSpeakerLogoAsync(int eventId, int id)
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
                    var cleared = await repository.SetSpeakerLogoAsync(eventId, id, null);
                    (result.StatusCode, result.StatusMessage) = (ContentSaveStatus)cleared.Result switch
                    {
                        ContentSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ContentSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        ContentSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.SpeakersDisabled),
                        ContentSaveStatus.Exists or ContentSaveStatus.UserInvalid or ContentSaveStatus.PhotoLimit or ContentSaveStatus.LookupInvalid => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (ContentSaveStatus)cleared.Result == ContentSaveStatus.Done ? cleared.FileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteSpeakerLogoFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.SpeakerLogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, EventLogMessages.EventFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
