namespace CatholicConnect.Donor.Infrastructure.Interfaces.Event
{
    /// <summary>
    /// Repository interface of Donor's own events of the Admin (Donor.usp_Event_Manage).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by EventService; the organisation and the user always come from the token (UserContextData).
    /// </summary>
    public interface IEventRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event List.
        /// Request Flow: EventService.GetListAsync() -> IEventRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Paging, search, sort, status and start-date range as given.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId DefaultNumber.Five, two result sets.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filters.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<EventListResult>> GetListAsync(EventQueryDTO query);

        /// <summary>
        /// Returns one event with its items and images.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Form in edit mode.
        /// Request Flow: EventService.GetByIdAsync() -> IEventRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId DefaultNumber.Four, three result sets.
        /// Response Details: The event, or null when it is not a not-deleted event of the organisation.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>The event, or null.</returns>
        Task<EventDetailResult?> GetByIdAsync(int eventId);

        /// <summary>
        /// Returns the stored file name of an image, for the download only.
        /// </summary>
        /// <remarks>
        /// Purpose: Event/GetImage.
        /// Request Flow: EventService.GetImageAsync() -> IEventRepository.GetImageFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId DefaultNumber.Eight.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The file name, or null.</returns>
        Task<StoredFileResult?> GetImageFileNameAsync(int eventId, int imageId);

        /// <summary>
        /// Returns the organisation's fund-raising events for a picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The event selects of the donation screens.
        /// Request Flow: EventService.GetPickerAsync() -> IEventRepository.GetPickerAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Deleted events only when asked for (the donation-list filter).
        /// Repository Interaction: Donor.usp_Event_Manage ActionId DefaultNumber.Nine.
        /// Response Details: The events by name.
        /// </remarks>
        /// <param name="includeDeleted">True to list deleted events too.</param>
        /// <returns>The events.</returns>
        Task<List<EventPickerResult>> GetPickerAsync(bool includeDeleted);

        /// <summary>
        /// Returns the default date range of the event list: the earliest and latest start date of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The default Date From / Date To of the Event List filter (legacy: every row shows on the first load).
        /// Request Flow: EventService.GetDateRangeAsync() -> IEventRepository.GetDateRangeAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The rows of the list with no status, date or search filter (the token organisation, not deleted).
        /// Repository Interaction: Donor.usp_Event_Manage ActionId DefaultNumber.Ten.
        /// Response Details: The range; both dates null when the organisation has no event.
        /// </remarks>
        /// <returns>The range.</returns>
        Task<ListDateRangeResult> GetDateRangeAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an event with its items.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Event.
        /// Request Flow: EventService.CreateAsync() -> IEventRepository.CreateAsync() -> SQL Server.
        /// Validation Details: None; EventCreateDTOValidator ran before the action.
        /// Business Logic: Trimmed texts; the items as the table type Donor.EventItemList.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId DefaultNumber.One.
        /// Response Details: The outcome row (Outcome, EventId).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<EventSaveResult> CreateAsync(EventCreateDTO input);

        /// <summary>
        /// Records a stored image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The image upload of the Event Form.
        /// Request Flow: EventService.UploadImageAsync() -> IEventRepository.AddImageAsync() -> SQL Server.
        /// Validation Details: None; EventImageDTOValidator ran before the action.
        /// Business Logic: The server-generated file name.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId DefaultNumber.Six.
        /// Response Details: The outcome row (Outcome, EventId, EventImageId).
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The outcome.</returns>
        Task<EventImageSaveResult> AddImageAsync(int eventId, string fileName);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event and its whole item list.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Event.
        /// Request Flow: EventService.UpdateAsync() -> IEventRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; EventUpdateDTOValidator ran before the action.
        /// Business Logic: Trimmed texts; the items as the table type Donor.EventItemList.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId DefaultNumber.Two.
        /// Response Details: The outcome row (Outcome, EventId).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<EventSaveResult> UpdateAsync(EventUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an event (soft).
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of the Event List.
        /// Request Flow: EventService.DeleteAsync() -> IEventRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId DefaultNumber.Three.
        /// Response Details: The outcome row (Outcome, EventId).
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>The outcome.</returns>
        Task<EventSaveResult> DeleteAsync(int eventId);

        /// <summary>
        /// Deletes the row of an image and answers its file name.
        /// </summary>
        /// <remarks>
        /// Purpose: The image delete of the Event Form.
        /// Request Flow: EventService.DeleteImageAsync() -> IEventRepository.DeleteImageAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId DefaultNumber.Seven.
        /// Response Details: The outcome row (Outcome, EventId, FileName).
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The outcome.</returns>
        Task<EventImageDeleteResult> DeleteImageAsync(int eventId, int imageId);

        #endregion DELETE Methods
    }
}
