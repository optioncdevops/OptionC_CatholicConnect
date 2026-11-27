namespace CatholicConnect.Donor.Application.Services.Event
{
    /// <summary>
    /// Business-logic implementation of IEventService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls IEventRepository, maps the outcome codes of the procedure (DonationOutcome) to a status and a catalog message, stores and serves the
    ///   event images through IFileHandlerService under ApplicationFilePath:Doc_BasePath (folder DonorFilePaths.EventImageFolder), and owns every
    ///   ResultArgs. The organisation is the token's (the repository passes it); an event of another organisation answers NotFound.
    /// </summary>
    public class EventService(IEventRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<EventService> logger): IEventService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event List.
        /// Request Flow: EventController.GetList() -> EventService.GetListAsync() -> IEventRepository.GetListAsync().
        /// Validation Details: EventQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls IEventRepository.GetListAsync() (Donor.usp_Event_Manage ActionId 5).
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetListAsync(EventQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetEventsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one event with its items and images.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Form in edit mode.
        /// Request Flow: EventController.GetById() -> EventService.GetByIdAsync() -> IEventRepository.GetByIdAsync().
        /// Validation Details: None.
        /// Business Logic: An unknown, deleted or another organisation's event is NotFound (404 with a message).
        /// Repository Interaction: Calls IEventRepository.GetByIdAsync() (Donor.usp_Event_Manage ActionId 4).
        /// Response Details: Success with an EventDetailResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>ResultArgs with the event.</returns>
        public async Task<ResultArgs> GetByIdAsync(int eventId)
        {
            var result = new ResultArgs();
            try
            {
                var detail = await repository.GetByIdAsync(eventId);
                if (detail is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.ResultData = detail;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetEventsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns an image of an event as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show an event image; the browser never receives a path.
        /// Request Flow: EventController.GetImage() -> EventService.GetImageAsync() -> IEventRepository.GetImageFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: None.
        /// Business Logic: Reads the file from DonorFilePaths.EventImageFolder; an unknown image, a deleted or another organisation's event, or a
        /// missing file (logged) is NotFound. The media type follows the extension (PNG or JPEG).
        /// Repository Interaction: Calls IEventRepository.GetImageFileNameAsync() (Donor.usp_Event_Manage ActionId 8).
        /// Response Details: Success with a FileDownloadResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> GetImageAsync(int eventId, int imageId)
        {
            var result = new ResultArgs();
            try
            {
                var stored = await repository.GetImageFileNameAsync(eventId, imageId);
                string? fileName = stored?.FileName;
                byte[]? content = string.IsNullOrEmpty(fileName) ? null : await fileHandler.GetFileAsync(DonorFilePaths.EventImageFolder, fileName);
                if (!string.IsNullOrEmpty(fileName) && content is null)
                {
                    AppLogger.LogWarning(logger, null, DonorLogMessages.EventImageFileMissing, imageId, eventId);
                }

                if (string.IsNullOrEmpty(fileName) || content is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    string extension = Path.GetExtension(fileName).ToLowerInvariant();
                    string contentType = string.Equals(extension, ImageUploadLimits.PngExtension, StringComparison.Ordinal) ? DonorFilePaths.PngContentType : DonorFilePaths.JpegContentType;
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = contentType };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.EventImageFailed, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the organisation's fund-raising events for a picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The event selects of the donation screens (later slices of phase 2).
        /// Request Flow: EventController.GetPicker() -> EventService.GetPickerAsync() -> IEventRepository.GetPickerAsync().
        /// Validation Details: None.
        /// Business Logic: Deleted events only when asked for (the donation-list filter, legacy).
        /// Repository Interaction: Calls IEventRepository.GetPickerAsync() (Donor.usp_Event_Manage ActionId 9).
        /// Response Details: Success with the events; InternalServerError (logged).
        /// </remarks>
        /// <param name="includeDeleted">True to list deleted events too.</param>
        /// <returns>ResultArgs with the events.</returns>
        public async Task<ResultArgs> GetPickerAsync(bool includeDeleted)
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetPickerAsync(includeDeleted);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetEventsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the default date range of the event list.
        /// </summary>
        /// <remarks>
        /// Purpose: The default Date From / Date To of the Event List filter (legacy: the earliest and latest event date, every row shows).
        /// Request Flow: EventController.GetDateRange() -> EventService.GetDateRangeAsync() -> IEventRepository.GetDateRangeAsync().
        /// Validation Details: None.
        /// Business Logic: Passes the result as given; an organisation without events is a success with both dates null.
        /// Repository Interaction: Calls IEventRepository.GetDateRangeAsync() (Donor.usp_Event_Manage ActionId 10).
        /// Response Details: Success with "Data Retrieved Successfully." and a ListDateRangeResult; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the range.</returns>
        public async Task<ResultArgs> GetDateRangeAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetDateRangeAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetEventsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an event with its items.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Event (the EMS editor's save, now Donor's own).
        /// Request Flow: EventController.Create() -> EventService.CreateAsync() -> IEventRepository.CreateAsync().
        /// Validation Details: EventCreateDTOValidator ran before the action.
        /// Business Logic: One transaction in the procedure. Outcomes: Done Created with the new id; NameInUse Conflict; InvalidReference
        /// UnprocessableEntity; any other code InternalServerError.
        /// Repository Interaction: Calls IEventRepository.CreateAsync() (Donor.usp_Event_Manage ActionId 1).
        /// Response Details: Created "Saved Successfully." with an EventSaveResult; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CreateAsync(EventCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.CreateAsync(input);
                if ((DonationOutcome)saved.Outcome == DonationOutcome.Done)
                {
                    result.ResultData = saved;
                    result.StatusCode = ErrorCodes.Created;
                    result.StatusMessage = ErrorMessages.SavedSuccessfully;
                }
                else
                {
                    MapRefusal(result, (DonationOutcome)saved.Outcome, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveEventFailed, 0, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores an image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The image upload of the Event Form (legacy UploadFiles kept the client's name; EMS stored a comma list of names).
        /// Request Flow: EventController.UploadImage() -> EventService.UploadImageAsync() -> IFileHandlerService.SaveFileAsAsync() and IEventRepository.AddImageAsync().
        /// Validation Details: EventImageDTOValidator ran before the action (PNG or JPEG by extension and content, at most 1 MB).
        /// Business Logic: Saves the file as {eventId}_{guid}{ext} in DonorFilePaths.EventImageFolder, then records it; when the event is unknown,
        /// has 5 images or the record fails, the new file is deleted again.
        /// Repository Interaction: Calls IEventRepository.AddImageAsync() (Donor.usp_Event_Manage ActionId 6).
        /// Response Details: Created "Saved Successfully." with an EventImageSaveResult; BadRequest "Image Is Required."; NotFound "No Record
        /// Found."; UnprocessableEntity "An Event Can Have At Most 5 Images."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The event and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadImageAsync(EventImageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (input.File is not { Length: > 0 })
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DonorMessages.ImageRequired;
                }
                else
                {
                    string wantedName = string.Format(CultureInfo.InvariantCulture, DonorFilePaths.StoredFileName, input.EventId, Guid.NewGuid(), Path.GetExtension(input.File.FileName).ToLowerInvariant());
                    storedName = await fileHandler.SaveFileAsAsync(input.File, DonorFilePaths.EventImageFolder, wantedName);
                    var saved = await repository.AddImageAsync(input.EventId, storedName);
                    if ((DonationOutcome)saved.Outcome == DonationOutcome.Done)
                    {
                        result.ResultData = saved;
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                    }
                    else
                    {
                        MapRefusal(result, (DonationOutcome)saved.Outcome, ErrorMessages.SaveFailed);
                        staleFile = storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.EventImageFailed, input.EventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            DeleteStoredFile(staleFile);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event and its whole item list.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Event.
        /// Request Flow: EventController.Update() -> EventService.UpdateAsync() -> IEventRepository.UpdateAsync().
        /// Validation Details: EventUpdateDTOValidator ran before the action.
        /// Business Logic: One transaction in the procedure (event, items updated, added and removed). Outcomes: Done Success; NotFound NotFound;
        /// NameInUse Conflict; InvalidReference UnprocessableEntity; any other code InternalServerError.
        /// Repository Interaction: Calls IEventRepository.UpdateAsync() (Donor.usp_Event_Manage ActionId 2).
        /// Response Details: Success "Updated Successfully."; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(EventUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.UpdateAsync(input);
                if ((DonationOutcome)saved.Outcome == DonationOutcome.Done)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                }
                else
                {
                    MapRefusal(result, (DonationOutcome)saved.Outcome, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveEventFailed, input.EventId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an event (soft).
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of the Event List (legacy EMS delete: IsDeleted 1; donations keep the event id).
        /// Request Flow: EventController.Delete() -> EventService.DeleteAsync() -> IEventRepository.DeleteAsync().
        /// Validation Details: None.
        /// Business Logic: Outcomes: Done Success; NotFound NotFound; any other code InternalServerError. Images and items stay.
        /// Repository Interaction: Calls IEventRepository.DeleteAsync() (Donor.usp_Event_Manage ActionId 3).
        /// Response Details: Success "Deleted Successfully."; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int eventId)
        {
            var result = new ResultArgs();
            try
            {
                var saved = await repository.DeleteAsync(eventId);
                if ((DonationOutcome)saved.Outcome == DonationOutcome.Done)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DeleteSuccess;
                }
                else
                {
                    MapRefusal(result, (DonationOutcome)saved.Outcome, ErrorMessages.DeleteFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveEventFailed, eventId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Deletes an image of an event: the row, then the file.
        /// </summary>
        /// <remarks>
        /// Purpose: The image delete of the Event Form.
        /// Request Flow: EventController.DeleteImage() -> EventService.DeleteImageAsync() -> IEventRepository.DeleteImageAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: None.
        /// Business Logic: The row is deleted first; the file named by the procedure is deleted only afterwards (a failed file delete is logged,
        /// the answer stays a success). Outcomes: Done Success; NotFound NotFound; any other code InternalServerError.
        /// Repository Interaction: Calls IEventRepository.DeleteImageAsync() (Donor.usp_Event_Manage ActionId 7).
        /// Response Details: Success "Deleted Successfully."; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteImageAsync(int eventId, int imageId)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                var saved = await repository.DeleteImageAsync(eventId, imageId);
                if ((DonationOutcome)saved.Outcome == DonationOutcome.Done)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DeleteSuccess;
                    staleFile = saved.FileName;
                }
                else
                {
                    MapRefusal(result, (DonationOutcome)saved.Outcome, ErrorMessages.DeleteFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.EventImageFailed, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            DeleteStoredFile(staleFile);
            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the event procedure to its status and message.
        /// </summary>
        /// <param name="result">The answer to fill.</param>
        /// <param name="outcome">The outcome code (not Done).</param>
        /// <param name="failedMessage">The message of an unexpected code.</param>
        private static void MapRefusal(ResultArgs result, DonationOutcome outcome, string failedMessage)
        {
            switch (outcome)
            {
                case DonationOutcome.NotFound:
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    break;
                case DonationOutcome.NameInUse:
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DonorMessages.EventNameInUse;
                    break;
                case DonationOutcome.ImageLimit:
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.EventImageLimit;
                    break;
                case DonationOutcome.InvalidReference:
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.EventItemsInvalid;
                    break;
                case DonationOutcome.Done:
                case DonationOutcome.ExistingDonor:
                case DonationOutcome.InvalidState:
                case DonationOutcome.AccountUnavailable:
                case DonationOutcome.InvalidReceiver:
                case DonationOutcome.Paid:
                default:
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = failedMessage;
                    break;
            }
        }

        /// <summary>
        /// Deletes a stored image file that the database no longer records (or never recorded); a failure is logged, never thrown.
        /// </summary>
        /// <param name="fileName">The file name in DonorFilePaths.EventImageFolder, or null for nothing.</param>
        private void DeleteStoredFile(string? fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return;
            }

            try
            {
                fileHandler.DeleteFile(Path.Combine(DonorFilePaths.EventImageFolder, fileName));
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, DonorLogMessages.FileCleanupFailed, fileName);
            }
        }

        #endregion Helpers
    }
}
