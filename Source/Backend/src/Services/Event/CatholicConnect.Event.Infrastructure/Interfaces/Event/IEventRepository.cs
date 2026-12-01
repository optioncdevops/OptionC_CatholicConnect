namespace CatholicConnect.Event.Infrastructure.Interfaces.Event
{
    /// <summary>
    /// Repository interface for the event operations of the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_Event_Manage used by EventService; the parish and the user come from UserContextData.
    /// </summary>
    public interface IEventRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the events of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Events grid and its tabs.
        /// Request Flow: IEventService.GetEventListAsync() -> IEventRepository.GetEventListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the tab, paging, search and sort as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs ActionId DefaultNumber.Five (list) of Event.usp_Event_Manage.
        /// Response Details: A PagedResult of EventListSummaryResult.
        /// </remarks>
        /// <param name="query">The tab, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<EventListSummaryResult>> GetEventListAsync(EventQueryDTO query);

        /// <summary>
        /// Reads one event with its images.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: IEventService.GetEventByIdAsync() -> IEventRepository.GetEventByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An event of another parish, or a deleted one, is not found.
        /// Repository Interaction: Runs ActionId DefaultNumber.Four (get by id) of Event.usp_Event_Manage.
        /// Response Details: The event, or null.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The event or null.</returns>
        Task<EventDetailResult?> GetEventByIdAsync(int id);

        /// <summary>
        /// Reads one page of the coordinator candidates (active users of the parish).
        /// </summary>
        /// <remarks>
        /// Purpose: The coordinator select of the event form.
        /// Request Flow: IEventService.GetCoordinatorListAsync() -> IEventRepository.GetCoordinatorListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging and search as given.
        /// Repository Interaction: Runs ActionId DefaultNumber.Eight (coordinators) of Event.usp_Event_Manage.
        /// Response Details: A PagedResult of CoordinatorResult.
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CoordinatorResult>> GetCoordinatorListAsync(CoordinatorQueryDTO query);

        /// <summary>
        /// Reads the lists of the event form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the event form in one call.
        /// Request Flow: IEventService.GetEventOptionsAsync() -> IEventRepository.GetEventOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure seeds the default sets of the parish once and makes sure the Completed status exists.
        /// Repository Interaction: Runs ActionId DefaultNumber.Nine (form options) of Event.usp_Event_Manage.
        /// Response Details: The five lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<EventOptionsResult> GetEventOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IEventService.AddEventAsync() -> IEventRepository.AddEventAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Joins the date and time texts into the local date and time; the procedure converts them to UTC and applies the rules.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (insert) of Event.usp_Event_Manage.
        /// Response Details: The outcome row: the new identifier, or a negative EventSaveStatus.
        /// </remarks>
        /// <param name="input">The event.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<EventSaveResult> AddEventAsync(EventDTO input);

        /// <summary>
        /// Copies an event of the parish with its setup into a new Planned event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Copy action of the event view page.
        /// Request Flow: IEventService.CopyEventAsync() -> IEventRepository.CopyEventAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure copies the event, its settings and its setup rows in one transaction and moves a past event to the next upcoming date.
        /// Repository Interaction: Runs StoredProcedure.EventCopy through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or 0 (not found) or a negative EventSaveStatus.
        /// </remarks>
        /// <param name="id">The identifier of the event to copy.</param>
        /// <returns>The outcome of the copy.</returns>
        Task<EventSaveResult> CopyEventAsync(int id);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IEventService.UpdateEventAsync() -> IEventRepository.UpdateEventAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Joins the date and time texts; the procedure refuses a Completed event, another parish's event and the broken rules.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (update) of Event.usp_Event_Manage.
        /// Response Details: The outcome row: 1 or an EventSaveStatus.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The event.</param>
        /// <returns>The outcome of the update.</returns>
        Task<EventSaveResult> UpdateEventAsync(int id, EventDTO input);

        /// <summary>
        /// Sets the status of an event (the one write a Completed event accepts).
        /// </summary>
        /// <remarks>
        /// Purpose: The Status buttons of the edit page, including the reopen.
        /// Request Flow: IEventService.UpdateEventStatusAsync() -> IEventRepository.UpdateEventStatusAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the status is of the parish and that Completed needs a started event.
        /// Repository Interaction: Runs ActionId DefaultNumber.Six (set status) of Event.usp_Event_Manage.
        /// Response Details: The outcome row: 1 or an EventSaveStatus.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The new status.</param>
        /// <returns>The outcome of the change.</returns>
        Task<EventSaveResult> UpdateEventStatusAsync(int id, EventStatusDTO input);

        /// <summary>
        /// Updates the greetings of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Greetings card of the edit page.
        /// Request Flow: IEventService.UpdateGreetingsAsync() -> IEventRepository.UpdateGreetingsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a Completed event.
        /// Repository Interaction: Runs ActionId DefaultNumber.Seven (update greetings) of Event.usp_Event_Manage.
        /// Response Details: The outcome row: 1 or an EventSaveStatus.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The two greetings.</param>
        /// <returns>The outcome of the update.</returns>
        Task<EventSaveResult> UpdateGreetingsAsync(int id, EventGreetingsDTO input);

        /// <summary>
        /// Archives an event of the parish: it leaves the lists and becomes read only until it is restored.
        /// </summary>
        /// <remarks>
        /// Purpose: The Archive icon of the Events grid.
        /// Request Flow: IEventService.ArchiveEventAsync() -> IEventRepository.ArchiveEventAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None; the procedure sets the flag of an event of the parish that is not deleted.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.Ten through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0 when the event is not found.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The outcome.</returns>
        Task<EventSaveResult> ArchiveEventAsync(int id);

        /// <summary>
        /// Restores an archived event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Restore icon of the Archived tab.
        /// Request Flow: IEventService.RestoreEventAsync() -> IEventRepository.RestoreEventAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None; the procedure clears the flag.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.Eleven through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0 when the event is not found.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The outcome.</returns>
        Task<EventSaveResult> RestoreEventAsync(int id);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Soft-deletes an event of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IEventService.DeleteEventAsync() -> IEventRepository.DeleteEventAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a Completed event and an event in use.
        /// Repository Interaction: Runs ActionId DefaultNumber.Three (delete) of Event.usp_Event_Manage.
        /// Response Details: The outcome row: 1 or an EventSaveStatus.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<EventSaveResult> DeleteEventAsync(int id);

        #endregion DELETE Methods
    }
}
