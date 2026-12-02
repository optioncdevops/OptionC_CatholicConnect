namespace CatholicConnect.Event.Application.Services.Sponsor
{
    /// <summary>
    /// Business-logic implementation of ISponsorService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Sponsors page, maps the typed procedure outcomes to catalog messages and explicit status codes, stores and removes the
    ///   logo files under the service file root with server-chosen names (the row is written first, the file second) and logs failures; the parish and the user are
    ///   the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class SponsorService(ISponsorRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<SponsorService> logger): ISponsorService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the sponsors of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Sponsors page.
        /// Request Flow: SponsorController.GetSponsors() -> SponsorService.GetSponsorListAsync() -> ISponsorRepository.GetSponsorListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No record found.".
        /// Repository Interaction: Calls ISponsorRepository.GetSponsorListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSponsorListAsync(EventContentQueryDTO query)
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
                    var page = await repository.GetSponsorListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSponsorsFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one sponsor of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: SponsorController.GetSponsorById() -> SponsorService.GetSponsorByIdAsync() -> ISponsorRepository.GetSponsorByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A sponsor of another event or parish, or a deleted one, answers NotFound with "No record found.".
        /// Repository Interaction: Calls ISponsorRepository.GetSponsorByIdAsync().
        /// Response Details: Success with "Data retrieved successfully." and the sponsor; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>ResultArgs containing the sponsor.</returns>
        public async Task<ResultArgs> GetSponsorByIdAsync(int eventId, int id)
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
                    var row = await repository.GetSponsorByIdAsync(eventId, id);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSponsorByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the logo of a sponsor as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on a sponsor card and the edit form; the browser never receives a path.
        /// Request Flow: SponsorController.GetSponsorLogo() -> SponsorService.GetSponsorLogoAsync() -> ISponsorRepository.GetSponsorLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads under the service file root only (EventFilePaths.SponsorLogoFolder); no logo, another event or parish, or a missing file answers NotFound.
        /// Repository Interaction: Calls ISponsorRepository.GetSponsorLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png, image/jpeg or image/gif); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetSponsorLogoAsync(int eventId, int id)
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
                    var found = await repository.GetSponsorLogoFileNameAsync(eventId, id);
                    byte[]? content = found.FileName is null ? null : await fileHandler.GetFileAsync(EventFilePaths.SponsorLogoFolder, found.FileName);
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
                AppLogger.LogError(logger, ex, EventLogMessages.GetSponsorLogoFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the Sponsorship Type list of the organisation of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The type dropdown of the sponsor form.
        /// Request Flow: SponsorController.GetSponsorshipTypes() -> SponsorService.GetSponsorshipTypesAsync() -> ISponsorRepository.GetSponsorshipTypesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the list is read for the event of the parish.
        /// Repository Interaction: Calls ISponsorRepository.GetSponsorshipTypesAsync().
        /// Response Details: Success with "Data retrieved successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the sponsorship types.</returns>
        public async Task<ResultArgs> GetSponsorshipTypesAsync(int eventId)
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
                    result.ResultData = await repository.GetSponsorshipTypesAsync(eventId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSponsorshipTypesFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a sponsor to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: SponsorController.SaveSponsor() -> SponsorService.AddSponsorAsync() -> ISponsorRepository.AddSponsorAsync().
        /// Validation Details: SponsorDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved successfully.", NotFound for an event that is not of the parish, Conflict for a
        /// Completed event or a switched-off module (no duplicate check: the legacy had none and a sponsor may give money and goods as two rows).
        /// Repository Interaction: Calls ISponsorRepository.AddSponsorAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The sponsor.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddSponsorAsync(int eventId, SponsorDTO input)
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
                    var saved = await repository.AddSponsorAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ContentSaveStatus)saved.Result switch
                    {
                        ContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ContentSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.SponsorshipTypeInvalid),
                        ContentSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        ContentSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.SponsorsDisabled),
                        ContentSaveStatus.Exists or ContentSaveStatus.UserInvalid or ContentSaveStatus.PhotoLimit or ContentSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveSponsorFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Uploads the logo of a sponsor, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo field of the sponsor form.
        /// Request Flow: SponsorController.UploadSponsorLogo() -> SponsorService.UploadSponsorLogoAsync() -> ISponsorRepository.SetSponsorLogoAsync() and IFileHandlerService.SaveFileAsAsync().
        /// Validation Details: EventLogoDTOValidator ran before the action (type, signature, size); the request must carry a user.
        /// Business Logic: The row is written first and the file saved second under a server-chosen name in EventFilePaths.SponsorLogoFolder; a failed save restores the
        /// previous logo; the previous file is removed after a success (a failed removal is logged, not shown).
        /// Repository Interaction: Calls ISponsorRepository.SetSponsorLogoAsync().
        /// Response Details: Success with "Saved successfully."; BadRequest; UnAuthorized; NotFound; Conflict for a Completed event or a switched-off module; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadSponsorLogoAsync(int eventId, int id, EventLogoDTO input)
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
                    var set = await repository.SetSponsorLogoAsync(eventId, id, fileName);
                    (result.StatusCode, result.StatusMessage) = (ContentSaveStatus)set.Result switch
                    {
                        ContentSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        ContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ContentSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        ContentSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.SponsorsDisabled),
                        ContentSaveStatus.Exists or ContentSaveStatus.UserInvalid or ContentSaveStatus.PhotoLimit or ContentSaveStatus.LookupInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if ((ContentSaveStatus)set.Result == ContentSaveStatus.Done)
                    {
                        try
                        {
                            await fileHandler.SaveFileAsAsync(input.File, EventFilePaths.SponsorLogoFolder, fileName);
                        }
                        catch (Exception)
                        {
                            await repository.SetSponsorLogoAsync(eventId, id, set.FileName);
                            throw;
                        }

                        staleFile = set.FileName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UploadSponsorLogoFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.SponsorLogoFolder, staleFile));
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
        /// Updates a sponsor of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: SponsorController.UpdateSponsor() -> SponsorService.UpdateSponsorAsync() -> ISponsorRepository.UpdateSponsorAsync().
        /// Validation Details: SponsorDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated successfully.", NotFound for an event or sponsor that is not of the parish, Conflict for a
        /// Completed event or a switched-off module.
        /// Repository Interaction: Calls ISponsorRepository.UpdateSponsorAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="input">The sponsor.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateSponsorAsync(int eventId, int id, SponsorDTO input)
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
                    var saved = await repository.UpdateSponsorAsync(eventId, id, input);
                    (result.StatusCode, result.StatusMessage) = (ContentSaveStatus)saved.Result switch
                    {
                        ContentSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ContentSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.SponsorshipTypeInvalid),
                        ContentSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        ContentSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.SponsorsDisabled),
                        ContentSaveStatus.Exists or ContentSaveStatus.UserInvalid or ContentSaveStatus.PhotoLimit or ContentSaveStatus.LookupInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateSponsorFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a sponsor of an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a sponsor card.
        /// Request Flow: SponsorController.DeleteSponsor() -> SponsorService.DeleteSponsorAsync() -> ISponsorRepository.DeleteSponsorAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted successfully.", NotFound, Conflict for a Completed event or a switched-off module. The row is
        /// kept flagged deleted and its logo file stays (decision P3-8).
        /// Repository Interaction: Calls ISponsorRepository.DeleteSponsorAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSponsorAsync(int eventId, int id)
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
                    var deleted = await repository.DeleteSponsorAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (ContentSaveStatus)deleted.Result switch
                    {
                        ContentSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ContentSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        ContentSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.SponsorsDisabled),
                        ContentSaveStatus.Exists or ContentSaveStatus.UserInvalid or ContentSaveStatus.PhotoLimit or ContentSaveStatus.LookupInvalid => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteSponsorFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the logo of a sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Remove" link of the logo field.
        /// Request Flow: SponsorController.DeleteSponsorLogo() -> SponsorService.DeleteSponsorLogoAsync() -> ISponsorRepository.SetSponsorLogoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is cleared first and the previous file removed second (a failed removal is logged, not shown); a sponsor without a logo answers
        /// "Deleted successfully." as well.
        /// Repository Interaction: Calls ISponsorRepository.SetSponsorLogoAsync() with no file name.
        /// Response Details: Success with "Deleted successfully."; UnAuthorized; NotFound; Conflict for a Completed event or a switched-off module; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSponsorLogoAsync(int eventId, int id)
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
                    var cleared = await repository.SetSponsorLogoAsync(eventId, id, null);
                    (result.StatusCode, result.StatusMessage) = (ContentSaveStatus)cleared.Result switch
                    {
                        ContentSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ContentSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        ContentSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.SponsorsDisabled),
                        ContentSaveStatus.Exists or ContentSaveStatus.UserInvalid or ContentSaveStatus.PhotoLimit or ContentSaveStatus.LookupInvalid => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (ContentSaveStatus)cleared.Result == ContentSaveStatus.Done ? cleared.FileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteSponsorLogoFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.SponsorLogoFolder, staleFile));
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
