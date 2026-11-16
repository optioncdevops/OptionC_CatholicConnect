namespace CatholicConnect.Event.Infrastructure.Interfaces.Discount
{
    /// <summary>
    /// Repository interface for the discounts of the tickets of an event and the price preview in the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_Discount_Manage used by DiscountService; the parish and the user come from UserContextData, never from the request.
    /// </summary>
    public interface IDiscountRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the discounts of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Discounts page.
        /// Request Flow: IDiscountService.GetDiscountListAsync() -> IDiscountRepository.GetDiscountListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: An event of another parish has no header row: the method answers null.
        /// Repository Interaction: Runs ActionId DefaultNumber.Five (list) of Event.usp_Discount_Manage (three result sets).
        /// Response Details: The page with the event header, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        Task<EventContentPage<DiscountResult>?> GetDiscountListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Reads one discount of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IDiscountService.GetDiscountByIdAsync() -> IDiscountRepository.GetDiscountByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A discount of another event or parish, or a deleted one, is not found.
        /// Repository Interaction: Runs ActionId DefaultNumber.Four (get by id) of Event.usp_Discount_Manage.
        /// Response Details: The discount, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>The discount, or null.</returns>
        Task<DiscountResult?> GetDiscountByIdAsync(int eventId, int id);

        /// <summary>
        /// Reads the live tickets of an event for the Ticket field of the discount form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Ticket field of the discount form (and the ticket of the price preview).
        /// Request Flow: IDiscountService.GetTicketOptionsAsync() -> IDiscountRepository.GetTicketOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An event of another parish has no row; an event holds at most 50 tickets.
        /// Repository Interaction: Runs ActionId DefaultNumber.Six (ticket options) of Event.usp_Discount_Manage.
        /// Response Details: The tickets, by name.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The tickets of the event.</returns>
        Task<List<TicketOptionResult>> GetTicketOptionsAsync(int eventId);

        /// <summary>
        /// Computes the price preview of one order of a ticket.
        /// </summary>
        /// <remarks>
        /// Purpose: Show what an order of a ticket costs with the discounts that apply today.
        /// Request Flow: IDiscountService.GetPricePreviewAsync() -> IDiscountRepository.GetPricePreviewAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The procedure computes the amounts (see script 089, ActionId 7).
        /// Repository Interaction: Runs ActionId DefaultNumber.Seven (price preview) of Event.usp_Discount_Manage.
        /// Response Details: The preview row with its outcome code.
        /// </remarks>
        /// <param name="query">The event, the ticket and the quantity.</param>
        /// <returns>The preview row.</returns>
        Task<PricePreviewResult> GetPricePreviewAsync(PricePreviewQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a discount to a ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IDiscountService.AddDiscountAsync() -> IDiscountRepository.AddDiscountAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure applies the rules (event, Completed, module, ticket, code, price, quantity, overlap) and stores the ticket numbers as ranges.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (insert) of Event.usp_Discount_Manage.
        /// Response Details: The outcome row: the new identifier, or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The discount.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<TicketingSaveResult> AddDiscountAsync(int eventId, DiscountDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a discount of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IDiscountService.UpdateDiscountAsync() -> IDiscountRepository.UpdateDiscountAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure applies the rules of the add and replaces the ranges of the discount.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (update) of Event.usp_Discount_Manage.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <param name="input">The discount.</param>
        /// <returns>The outcome of the update.</returns>
        Task<TicketingSaveResult> UpdateDiscountAsync(int eventId, int id, DiscountDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a discount of an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a discount row.
        /// Request Flow: IDiscountService.DeleteDiscountAsync() -> IDiscountRepository.DeleteDiscountAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock and the module switch, and flags the row deleted.
        /// Repository Interaction: Runs ActionId DefaultNumber.Three (delete) of Event.usp_Discount_Manage.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<TicketingSaveResult> DeleteDiscountAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
