namespace CatholicConnect.Event.Application.Services.EventFile
{
    /// <summary>
    /// Business-logic implementation of IEventFileService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the image and logo actions, stores and removes the files under the service file root with server-chosen names (the row is
    ///   written first, the file second), maps the procedure outcomes to catalog messages and logs failures; the parish and the user are the signed-in user's.
    /// </summary>
    public class EventFileService(IEventFileRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<EventFileService> logger): IEventFileService
    {
        #region GET Methods

        /// <summary>
        /// Returns one cover image of an event as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a cover image; the browser never receives a path.
        /// Request Flow: EventFileController.GetEventImage() -> EventFileService.GetEventImageAsync() -> IEventFileRepository.GetImageFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads under the service file root only; an image of another parish, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IEventFileRepository.GetImageFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png, image/jpeg or image/gif); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetEventImageAsync(int eventId, int imageId)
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
                    var found = await repository.GetImageFileNameAsync(eventId, imageId);
                    byte[]? content = found.FileName is null ? null : await fileHandler.GetFileAsync(EventFilePaths.ImageFolder, found.FileName);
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
                AppLogger.LogError(logger, ex, EventLogMessages.GetEventImageFailed, imageId, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the organizer logo of an event as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the organizer logo.
        /// Request Flow: EventFileController.GetOrganizerLogo() -> EventFileService.GetOrganizerLogoAsync() -> IEventFileRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads under the service file root only; no logo, another parish or a missing file answers NotFound.
        /// Repository Interaction: Calls IEventFileRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png, image/jpeg or image/gif); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetOrganizerLogoAsync(int eventId)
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
                    var found = await repository.GetLogoFileNameAsync(eventId);
                    byte[]? content = found.FileName is null ? null : await fileHandler.GetFileAsync(EventFilePaths.LogoFolder, found.FileName);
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
                AppLogger.LogError(logger, ex, EventLogMessages.GetOrganizerLogoFailed, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Uploads one or more cover images of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cover Images card of the edit page.
        /// Request Flow: EventFileController.UploadEventImages() -> EventFileService.UploadEventImagesAsync() -> IEventFileRepository.AddImageAsync() and IFileHandlerService.SaveFileAsAsync().
        /// Validation Details: EventImagesDTOValidator ran before the action (type, signature, size, count); the request must carry a user.
        /// Business Logic: For each file the row is written first and the file saved second under a server-chosen name; a failed save removes the row; the limit of 10 images, the missing
        /// event and the Completed lock come from the procedure and stop the upload with their own message.
        /// Repository Interaction: Calls IEventFileRepository.AddImageAsync() and, after a failed save, DeleteImageAsync().
        /// Response Details: Created with "Saved Successfully." and the new image ids; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The files.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadEventImagesAsync(int eventId, EventImagesDTO input)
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
                    var ids = new List<int>();
                    bool stopped = false;
                    foreach (var file in input.Files)
                    {
                        string fileName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
                        var added = await repository.AddImageAsync(eventId, fileName);
                        if (added.Result <= 0)
                        {
                            (result.StatusCode, result.StatusMessage) = (EventSaveStatus)added.Result switch
                            {
                                EventSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                                EventSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                                EventSaveStatus.ImageLimit => (ErrorCodes.UnprocessableEntity, EventMessages.EventImageLimit),
                                EventSaveStatus.NameExists or EventSaveStatus.LookupInvalid or EventSaveStatus.CoordinatorInvalid or EventSaveStatus.InUse or EventSaveStatus.DateInvalid or EventSaveStatus.NotStarted or EventSaveStatus.Done or EventSaveStatus.NotUpcoming or EventSaveStatus.CurrencyInvalid or EventSaveStatus.CurrencyLocked or EventSaveStatus.OngoingNotStarted or EventSaveStatus.Archived => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                            };
                            stopped = true;
                            break;
                        }

                        try
                        {
                            await fileHandler.SaveFileAsAsync(file, EventFilePaths.ImageFolder, fileName);
                        }
                        catch (Exception)
                        {
                            await repository.DeleteImageAsync(eventId, added.Result);
                            throw;
                        }

                        ids.Add(added.Result);
                    }

                    if (!stopped)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                    }

                    result.ResultData = ids;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UploadEventImagesFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Uploads the organizer logo of an event, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organizer Logo card of the edit page.
        /// Request Flow: EventFileController.UploadOrganizerLogo() -> EventFileService.UploadOrganizerLogoAsync() -> IEventFileRepository.SetLogoAsync() and IFileHandlerService.SaveFileAsAsync().
        /// Validation Details: EventLogoDTOValidator ran before the action (type, signature, size); the request must carry a user.
        /// Business Logic: The row is written first and the file saved second under a server-chosen name; a failed save restores the previous logo; the previous file is removed after a success.
        /// Repository Interaction: Calls IEventFileRepository.SetLogoAsync().
        /// Response Details: Success with "Saved Successfully."; UnAuthorized; NotFound; Conflict for a Completed event; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadOrganizerLogoAsync(int eventId, EventLogoDTO input)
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
                    var set = await repository.SetLogoAsync(eventId, fileName);
                    (result.StatusCode, result.StatusMessage) = (EventSaveStatus)set.Result switch
                    {
                        EventSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        EventSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        EventSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        EventSaveStatus.NameExists or EventSaveStatus.LookupInvalid or EventSaveStatus.CoordinatorInvalid or EventSaveStatus.InUse or EventSaveStatus.DateInvalid or EventSaveStatus.NotStarted or EventSaveStatus.ImageLimit or EventSaveStatus.NotUpcoming or EventSaveStatus.CurrencyInvalid or EventSaveStatus.CurrencyLocked or EventSaveStatus.OngoingNotStarted or EventSaveStatus.Archived => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if ((EventSaveStatus)set.Result == EventSaveStatus.Done)
                    {
                        try
                        {
                            await fileHandler.SaveFileAsAsync(input.File, EventFilePaths.LogoFolder, fileName);
                        }
                        catch (Exception)
                        {
                            await repository.SetLogoAsync(eventId, set.FileName);
                            throw;
                        }

                        staleFile = set.FileName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UploadOrganizerLogoFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.LogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, EventLogMessages.EventFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one cover image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an image.
        /// Request Flow: EventFileController.DeleteEventImage() -> EventFileService.DeleteEventImageAsync() -> IEventFileRepository.DeleteImageAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is deleted first and the file second; a failed file delete is logged, not shown.
        /// Repository Interaction: Calls IEventFileRepository.DeleteImageAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict for a Completed event; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteEventImageAsync(int eventId, int imageId)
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
                    var deleted = await repository.DeleteImageAsync(eventId, imageId);
                    (result.StatusCode, result.StatusMessage) = (EventSaveStatus)deleted.Result switch
                    {
                        EventSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        EventSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        EventSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        EventSaveStatus.NameExists or EventSaveStatus.LookupInvalid or EventSaveStatus.CoordinatorInvalid or EventSaveStatus.InUse or EventSaveStatus.DateInvalid or EventSaveStatus.NotStarted or EventSaveStatus.ImageLimit or EventSaveStatus.NotUpcoming or EventSaveStatus.CurrencyInvalid or EventSaveStatus.CurrencyLocked or EventSaveStatus.OngoingNotStarted or EventSaveStatus.Archived => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (EventSaveStatus)deleted.Result == EventSaveStatus.Done ? deleted.FileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteEventImageFailed, imageId, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.ImageFolder, staleFile));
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
