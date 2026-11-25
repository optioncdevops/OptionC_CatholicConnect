namespace CatholicConnect.Donor.Application.Contracts.Event
{
    /// <summary>
    /// Service contract of Donor's own events of the Admin (legacy D-B.5 rebuilt; the EMS editor's fields, PHASE.md 1.1).
    /// Acts as the business-logic layer between EventController and IEventRepository.
    /// </summary>
    public interface IEventService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event List.
        /// Request Flow: EventController.GetList() -> IEventService.GetListAsync() -> IEventRepository.GetListAsync().
        /// Validation Details: EventQueryDTOValidator ran before the action.
        /// Business Logic: None beyond the procedure.
        /// Repository Interaction: Calls IEventRepository.GetListAsync().
        /// Response Details: ResultArgs with a PagedResult, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetListAsync(EventQueryDTO query);

        /// <summary>
        /// Returns one event with its items and images.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Form in edit mode.
        /// Request Flow: EventController.GetById() -> IEventService.GetByIdAsync() -> IEventRepository.GetByIdAsync().
        /// Validation Details: None.
        /// Business Logic: An event of another organisation is NotFound.
        /// Repository Interaction: Calls IEventRepository.GetByIdAsync().
        /// Response Details: ResultArgs with the event, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>ResultArgs with the event.</returns>
        Task<ResultArgs> GetByIdAsync(int eventId);

        /// <summary>
        /// Returns an image of an event as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show an event image; the browser never receives a path.
        /// Request Flow: EventController.GetImage() -> IEventService.GetImageAsync() -> IEventRepository.GetImageFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: None.
        /// Business Logic: An unknown image or a missing file is NotFound.
        /// Repository Interaction: Calls IEventRepository.GetImageFileNameAsync().
        /// Response Details: ResultArgs with a FileDownloadResult, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> GetImageAsync(int eventId, int imageId);

        /// <summary>
        /// Returns the organisation's fund-raising events for a picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The event selects of the donation screens.
        /// Request Flow: EventController.GetPicker() -> IEventService.GetPickerAsync() -> IEventRepository.GetPickerAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the procedure.
        /// Repository Interaction: Calls IEventRepository.GetPickerAsync().
        /// Response Details: ResultArgs with the events, or InternalServerError.
        /// </remarks>
        /// <param name="includeDeleted">True to list deleted events too.</param>
        /// <returns>ResultArgs with the events.</returns>
        Task<ResultArgs> GetPickerAsync(bool includeDeleted);

        /// <summary>
        /// Returns the default date range of the event list.
        /// </summary>
        /// <remarks>
        /// Purpose: The default Date From / Date To of the Event List filter.
        /// Request Flow: EventController.GetDateRange() -> IEventService.GetDateRangeAsync() -> IEventRepository.GetDateRangeAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the procedure; no event is a success with both dates null.
        /// Repository Interaction: Calls IEventRepository.GetDateRangeAsync().
        /// Response Details: ResultArgs with the range, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the range.</returns>
        Task<ResultArgs> GetDateRangeAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an event with its items.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Event.
        /// Request Flow: EventController.Create() -> IEventService.CreateAsync() -> IEventRepository.CreateAsync().
        /// Validation Details: EventCreateDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IEventRepository.CreateAsync().
        /// Response Details: ResultArgs with Created, Conflict, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CreateAsync(EventCreateDTO input);

        /// <summary>
        /// Stores an image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The image upload of the Event Form.
        /// Request Flow: EventController.UploadImage() -> IEventService.UploadImageAsync() -> IFileHandlerService.SaveFileAsAsync() and IEventRepository.AddImageAsync().
        /// Validation Details: EventImageDTOValidator ran before the action.
        /// Business Logic: Server-generated file name; the new file is deleted when the image is not recorded.
        /// Repository Interaction: Calls IEventRepository.AddImageAsync().
        /// Response Details: ResultArgs with Created, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The event and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadImageAsync(EventImageDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event and its whole item list.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Event.
        /// Request Flow: EventController.Update() -> IEventService.UpdateAsync() -> IEventRepository.UpdateAsync().
        /// Validation Details: EventUpdateDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IEventRepository.UpdateAsync().
        /// Response Details: ResultArgs with Success, NotFound, Conflict, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(EventUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an event (soft).
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of the Event List.
        /// Request Flow: EventController.Delete() -> IEventService.DeleteAsync() -> IEventRepository.DeleteAsync().
        /// Validation Details: None.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IEventRepository.DeleteAsync().
        /// Response Details: ResultArgs with Success, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int eventId);

        /// <summary>
        /// Deletes an image of an event: the row, then the file.
        /// </summary>
        /// <remarks>
        /// Purpose: The image delete of the Event Form.
        /// Request Flow: EventController.DeleteImage() -> IEventService.DeleteImageAsync() -> IEventRepository.DeleteImageAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: None.
        /// Business Logic: The file is deleted only after the row is gone.
        /// Repository Interaction: Calls IEventRepository.DeleteImageAsync().
        /// Response Details: ResultArgs with Success, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteImageAsync(int eventId, int imageId);

        #endregion DELETE Methods
    }
}
