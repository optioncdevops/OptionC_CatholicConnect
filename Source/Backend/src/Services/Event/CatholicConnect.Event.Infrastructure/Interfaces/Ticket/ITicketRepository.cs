namespace CatholicConnect.Event.Infrastructure.Interfaces.Ticket
{
    /// <summary>
    /// Repository interface for the tickets of an event in the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_Ticket_Manage used by TicketService; the parish and the user come from UserContextData, never from the request.
    /// </summary>
    public interface ITicketRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the tickets of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Tickets page.
        /// Request Flow: ITicketService.GetTicketListAsync() -> ITicketRepository.GetTicketListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: An event of another parish has no header row: the method answers null.
        /// Repository Interaction: Runs ActionId DefaultNumber.Five (list) of Event.usp_Ticket_Manage (three result sets).
        /// Response Details: The page with the event header, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        Task<TicketPage?> GetTicketListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Reads one ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: ITicketService.GetTicketByIdAsync() -> ITicketRepository.GetTicketByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A ticket of another event or parish, or a deleted one, is not found.
        /// Repository Interaction: Runs ActionId DefaultNumber.Four (get by id) of Event.usp_Ticket_Manage.
        /// Response Details: The ticket, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>The ticket, or null.</returns>
        Task<TicketResult?> GetTicketByIdAsync(int eventId, int id);

        /// <summary>
        /// Reads the ticket types of the parish, seeding the default set once.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Ticket Type field of the ticket form.
        /// Request Flow: ITicketService.GetTicketTypesAsync() -> ITicketRepository.GetTicketTypesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The default ticket types are copied to the parish on the first call (as the Ticket Types page does); at most 500 rows by name.
        /// Repository Interaction: Runs ActionId DefaultNumber.Six (ticket types) of Event.usp_Ticket_Manage.
        /// Response Details: The ticket types.
        /// </remarks>
        /// <returns>The ticket types of the parish.</returns>
        Task<List<EventLookupResult>> GetTicketTypesAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a ticket to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ITicketService.AddTicketAsync() -> ITicketRepository.AddTicketAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure applies the rules (event, Completed, module, ticket type, sales period, 50 tickets, one per type, capacity) and generates the code.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (insert) of Event.usp_Ticket_Manage.
        /// Response Details: The outcome row: the new identifier, or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<TicketingSaveResult> AddTicketAsync(int eventId, TicketDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ITicketService.UpdateTicketAsync() -> ITicketRepository.UpdateTicketAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure applies the rules of the add (the sales end must be in the future only when it changes); the code is not changed.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (update) of Event.usp_Ticket_Manage.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <param name="input">The ticket.</param>
        /// <returns>The outcome of the update.</returns>
        Task<TicketingSaveResult> UpdateTicketAsync(int eventId, int id, TicketDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a ticket of an event and its discounts (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a ticket row.
        /// Request Flow: ITicketService.DeleteTicketAsync() -> ITicketRepository.DeleteTicketAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock and the module switch, and flags the ticket and its live discounts deleted.
        /// Repository Interaction: Runs ActionId DefaultNumber.Three (delete) of Event.usp_Ticket_Manage.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<TicketingSaveResult> DeleteTicketAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
