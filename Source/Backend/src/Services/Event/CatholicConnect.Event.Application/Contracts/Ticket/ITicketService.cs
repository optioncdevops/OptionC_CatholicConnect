namespace CatholicConnect.Event.Application.Contracts.Ticket
{
    /// <summary>
    /// Service interface for the tickets of an event in the Event microservice.
    /// Service Responsibility:
    /// - Declares the business operations of the Tickets page (list, view, ticket types, add, edit, delete); every method answers a ResultArgs with an explicit status
    ///   code and a catalog message; the parish and the user are the signed-in user's.
    /// </summary>
    public interface ITicketService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the tickets of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Tickets page.
        /// Request Flow: TicketController.GetTickets() -> ITicketService.GetTicketListAsync() -> ITicketRepository.GetTicketListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls ITicketRepository.GetTicketListAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetTicketListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Returns one ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: TicketController.GetTicketById() -> ITicketService.GetTicketByIdAsync() -> ITicketRepository.GetTicketByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A ticket of another event or parish, or a deleted one, answers NotFound.
        /// Repository Interaction: Calls ITicketRepository.GetTicketByIdAsync().
        /// Response Details: Success with the ticket; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>ResultArgs containing the ticket.</returns>
        Task<ResultArgs> GetTicketByIdAsync(int eventId, int id);

        /// <summary>
        /// Returns the ticket types of the parish for the ticket form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Ticket Type field.
        /// Request Flow: TicketController.GetTicketTypes() -> ITicketService.GetTicketTypesAsync() -> ITicketRepository.GetTicketTypesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The default ticket types are copied to the parish on the first call.
        /// Repository Interaction: Calls ITicketRepository.GetTicketTypesAsync().
        /// Response Details: Success with the list; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the ticket types.</returns>
        Task<ResultArgs> GetTicketTypesAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a ticket to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: TicketController.SaveTicket() -> ITicketService.AddTicketAsync() -> ITicketRepository.AddTicketAsync().
        /// Validation Details: TicketDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message.
        /// Repository Interaction: Calls ITicketRepository.AddTicketAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddTicketAsync(int eventId, TicketDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: TicketController.UpdateTicket() -> ITicketService.UpdateTicketAsync() -> ITicketRepository.UpdateTicketAsync().
        /// Validation Details: TicketDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message.
        /// Repository Interaction: Calls ITicketRepository.UpdateTicketAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <param name="input">The ticket.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateTicketAsync(int eventId, int id, TicketDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a ticket of an event and its discounts (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a ticket row.
        /// Request Flow: TicketController.DeleteTicket() -> ITicketService.DeleteTicketAsync() -> ITicketRepository.DeleteTicketAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message.
        /// Repository Interaction: Calls ITicketRepository.DeleteTicketAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteTicketAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
