namespace CatholicConnect.Event.Application.Contracts.Event
{
    /// <summary>
    /// Service contract for the event operations of the Event microservice.
    /// Acts as the business-logic layer between EventController and IEventRepository.
    /// Responsibility:
    /// - Declares the event list, form, status, greetings and delete operations; the parish and the user are the signed-in user's.
    /// </summary>
    public interface IEventService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the events of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Events grid and its tabs.
        /// Request Flow: EventController.GetEvents() -> IEventService.GetEventListAsync() -> IEventRepository.GetEventListAsync().
        /// Validation Details: EventQueryDTOValidator ran before the action.
        /// Business Logic: Passes the values on; the tab comes from the dates on the server clock.
        /// Repository Interaction: Calls IEventRepository.GetEventListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The tab, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetEventListAsync(EventQueryDTO query);

        /// <summary>
        /// Returns one event with its images.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: EventController.GetEventById() -> IEventService.GetEventByIdAsync() -> IEventRepository.GetEventByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IEventRepository.GetEventByIdAsync().
        /// Response Details: Success with the event; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>ResultArgs containing the event.</returns>
        Task<ResultArgs> GetEventByIdAsync(int id);

        /// <summary>
        /// Returns one page of the coordinator candidates.
        /// </summary>
        /// <remarks>
        /// Purpose: The coordinator select of the event form.
        /// Request Flow: EventController.GetCoordinators() -> IEventService.GetCoordinatorListAsync() -> IEventRepository.GetCoordinatorListAsync().
        /// Validation Details: CoordinatorQueryDTOValidator ran before the action.
        /// Business Logic: Passes the values on.
        /// Repository Interaction: Calls IEventRepository.GetCoordinatorListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCoordinatorListAsync(CoordinatorQueryDTO query);

        /// <summary>
        /// Returns the lists of the event form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the event form in one call.
        /// Request Flow: EventController.GetEventOptions() -> IEventService.GetEventOptionsAsync() -> IEventRepository.GetEventOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls IEventRepository.GetEventOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetEventOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: EventController.SaveEvent() -> IEventService.AddEventAsync() -> IEventRepository.AddEventAsync().
        /// Validation Details: EventDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message.
        /// Repository Interaction: Calls IEventRepository.AddEventAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The event.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddEventAsync(EventDTO input);

        /// <summary>
        /// Copies an event with its setup into a new Planned event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Copy action of the event view page.
        /// Request Flow: EventController.CopyEvent() -> IEventService.CopyEventAsync() -> IEventRepository.CopyEventAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Copied successfully.", NotFound, UnprocessableEntity when the parish has no Planned status.
        /// Repository Interaction: Calls IEventRepository.CopyEventAsync().
        /// Response Details: ResultArgs with Created, UnAuthorized, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="id">The identifier of the event to copy.</param>
        /// <returns>ResultArgs with the new identifier.</returns>
        Task<ResultArgs> CopyEventAsync(int id);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: EventController.UpdateEvent() -> IEventService.UpdateEventAsync() -> IEventRepository.UpdateEventAsync().
        /// Validation Details: EventDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message; a Completed event is locked.
        /// Repository Interaction: Calls IEventRepository.UpdateEventAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The event.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateEventAsync(int id, EventDTO input);

        /// <summary>
        /// Sets the status of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Status buttons of the edit page, including the reopen of a Completed event.
        /// Request Flow: EventController.UpdateEventStatus() -> IEventService.UpdateEventStatusAsync() -> IEventRepository.UpdateEventStatusAsync().
        /// Validation Details: EventStatusDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message.
        /// Repository Interaction: Calls IEventRepository.UpdateEventStatusAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateEventStatusAsync(int id, EventStatusDTO input);

        /// <summary>
        /// Updates the greetings of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Greetings card of the edit page.
        /// Request Flow: EventController.UpdateGreetings() -> IEventService.UpdateGreetingsAsync() -> IEventRepository.UpdateGreetingsAsync().
        /// Validation Details: EventGreetingsDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message; a Completed event is locked.
        /// Repository Interaction: Calls IEventRepository.UpdateGreetingsAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The two greetings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateGreetingsAsync(int id, EventGreetingsDTO input);

        /// <summary>
        /// Archives an event: it leaves the lists and becomes read only until it is restored.
        /// </summary>
        /// <remarks>
        /// Purpose: The Archive icon of the Events grid.
        /// Request Flow: EventController.ArchiveEvent() -> IEventService.ArchiveEventAsync() -> IEventRepository.ArchiveEventAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Archived successfully." or NotFound.
        /// Repository Interaction: Calls IEventRepository.ArchiveEventAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ArchiveEventAsync(int id);

        /// <summary>
        /// Restores an archived event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Restore icon of the Archived tab.
        /// Request Flow: EventController.RestoreEvent() -> IEventService.RestoreEventAsync() -> IEventRepository.RestoreEventAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Restored successfully." or NotFound.
        /// Repository Interaction: Calls IEventRepository.RestoreEventAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RestoreEventAsync(int id);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: EventController.DeleteEvent() -> IEventService.DeleteEventAsync() -> IEventRepository.DeleteEventAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome; a Completed event and an event in use are refused.
        /// Repository Interaction: Calls IEventRepository.DeleteEventAsync().
        /// Response Details: Success with "Deleted successfully."; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteEventAsync(int id);

        #endregion DELETE Methods
    }
}
