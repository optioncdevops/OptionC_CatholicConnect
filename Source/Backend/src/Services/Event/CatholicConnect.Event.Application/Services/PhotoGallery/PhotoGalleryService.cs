namespace CatholicConnect.Event.Application.Services.PhotoGallery
{
    /// <summary>
    /// Business-logic implementation of IPhotoGalleryService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Photo Gallery page, stores and removes the photo files under the service file root with server-chosen names (the row is
    ///   written first, the file second), maps the procedure outcomes to catalog messages and logs failures; the parish and the user are the signed-in user's.
    /// </summary>
    public class PhotoGalleryService(IPhotoGalleryRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<PhotoGalleryService> logger): IPhotoGalleryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the photos of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Photo Gallery page.
        /// Request Flow: PhotoGalleryController.GetPhotos() -> PhotoGalleryService.GetPhotoListAsync() -> IPhotoGalleryRepository.GetPhotoListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No record found."; newest first unless createdAt ascending is asked.
        /// Repository Interaction: Calls IPhotoGalleryRepository.GetPhotoListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetPhotoListAsync(EventContentQueryDTO query)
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
                    var page = await repository.GetPhotoListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetPhotosFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one photo of an event as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a photo in the grid and the lightbox; the browser never receives a path.
        /// Request Flow: PhotoGalleryController.GetPhoto() -> PhotoGalleryService.GetPhotoAsync() -> IPhotoGalleryRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads under the service file root only (EventFilePaths.GalleryFolder); a photo of another event or parish, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IPhotoGalleryRepository.GetPhotoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png, image/jpeg or image/gif); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetPhotoAsync(int eventId, int id)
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
                    var found = await repository.GetPhotoFileNameAsync(eventId, id);
                    byte[]? content = found.FileName is null ? null : await fileHandler.GetFileAsync(EventFilePaths.GalleryFolder, found.FileName);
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
                AppLogger.LogError(logger, ex, EventLogMessages.GetPhotoFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Uploads one or more photos to the gallery of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload page of the gallery.
        /// Request Flow: PhotoGalleryController.UploadPhotos() -> PhotoGalleryService.UploadPhotosAsync() -> IPhotoGalleryRepository.AddPhotoAsync() and IFileHandlerService.SaveFileAsAsync().
        /// Validation Details: EventPhotosDTOValidator ran before the action (type, signature, size, count, total size); the request must carry a user.
        /// Business Logic: For each file the row is written first and the file saved second under a server-chosen name in EventFilePaths.GalleryFolder; a failed save removes
        /// the row; the limit of 200 photos, a missing event, the Completed lock and a switched-off module stop the upload with their own message (the photos saved
        /// before the stop stay, and their ids are returned).
        /// Repository Interaction: Calls IPhotoGalleryRepository.AddPhotoAsync() and, after a failed save, DeletePhotoAsync().
        /// Response Details: Created with "Saved successfully." and the new photo ids; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The files.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadPhotosAsync(int eventId, EventPhotosDTO input)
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
                        var added = await repository.AddPhotoAsync(eventId, fileName);
                        if (added.Result <= 0)
                        {
                            (result.StatusCode, result.StatusMessage) = (ContentSaveStatus)added.Result switch
                            {
                                ContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                                ContentSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                                ContentSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.PhotoGalleryDisabled),
                                ContentSaveStatus.PhotoLimit => (ErrorCodes.UnprocessableEntity, EventMessages.PhotoLimit),
                                ContentSaveStatus.Exists or ContentSaveStatus.UserInvalid or ContentSaveStatus.Done or ContentSaveStatus.LookupInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                            };
                            stopped = true;
                            break;
                        }

                        try
                        {
                            await fileHandler.SaveFileAsAsync(file, EventFilePaths.GalleryFolder, fileName);
                        }
                        catch (Exception storeException)
                        {
                            AppLogger.LogError(logger, storeException, EventLogMessages.UploadPhotosFailed, eventId, userContext.UserId);
                            try
                            {
                                _ = await repository.DeletePhotoAsync(eventId, added.Result);
                            }
                            catch (Exception cleanupException)
                            {
                                AppLogger.LogError(logger, cleanupException, EventLogMessages.UploadPhotosFailed, eventId, userContext.UserId);
                            }

                            // No storage folder configured (ApplicationFilePath:Doc_BasePath empty) is a deployment fault: say so instead of a generic failure.
                            (result.StatusCode, result.StatusMessage) = (ErrorCodes.InternalServerError, storeException is InvalidOperationException ? EventMessages.PhotoStorageNotConfigured : EventMessages.PhotoSaveFailed);
                            stopped = true;
                            break;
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
                AppLogger.LogError(logger, ex, EventLogMessages.UploadPhotosFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one photo of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a photo.
        /// Request Flow: PhotoGalleryController.DeletePhoto() -> PhotoGalleryService.DeletePhotoAsync() -> IPhotoGalleryRepository.DeletePhotoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is deleted first and the file second (decision P3-8; the legacy left the file on disk); a failed file delete is logged, not shown.
        /// Repository Interaction: Calls IPhotoGalleryRepository.DeletePhotoAsync().
        /// Response Details: Success with "Deleted successfully."; UnAuthorized; NotFound; Conflict for a Completed event or a switched-off module; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeletePhotoAsync(int eventId, int id)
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
                    var deleted = await repository.DeletePhotoAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (ContentSaveStatus)deleted.Result switch
                    {
                        ContentSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ContentSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        ContentSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.PhotoGalleryDisabled),
                        ContentSaveStatus.Exists or ContentSaveStatus.UserInvalid or ContentSaveStatus.PhotoLimit or ContentSaveStatus.LookupInvalid => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (ContentSaveStatus)deleted.Result == ContentSaveStatus.Done ? deleted.FileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeletePhotoFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.GalleryFolder, staleFile));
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
