namespace CatholicConnect.Event.Application.Contracts.Discount
{
    /// <summary>
    /// Service interface for the discounts of the tickets of an event and the price preview in the Event microservice.
    /// Service Responsibility:
    /// - Declares the business operations of the Discounts page (list, view, ticket options, price preview, add, edit, delete); every method answers a ResultArgs
    ///   with an explicit status code and a catalog message; the parish and the user are the signed-in user's.
    /// </summary>
    public interface IDiscountService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the discounts of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Discounts page.
        /// Request Flow: DiscountController.GetDiscounts() -> IDiscountService.GetDiscountListAsync() -> IDiscountRepository.GetDiscountListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IDiscountRepository.GetDiscountListAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetDiscountListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Returns one discount of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: DiscountController.GetDiscountById() -> IDiscountService.GetDiscountByIdAsync() -> IDiscountRepository.GetDiscountByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A discount of another event or parish, or a deleted one, answers NotFound.
        /// Repository Interaction: Calls IDiscountRepository.GetDiscountByIdAsync().
        /// Response Details: Success with the discount; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>ResultArgs containing the discount.</returns>
        Task<ResultArgs> GetDiscountByIdAsync(int eventId, int id);

        /// <summary>
        /// Returns the live tickets of an event for the Ticket field of the discount form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Ticket field of the discount form and of the price preview.
        /// Request Flow: DiscountController.GetDiscountTickets() -> IDiscountService.GetTicketOptionsAsync() -> IDiscountRepository.GetTicketOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers an empty list.
        /// Repository Interaction: Calls IDiscountRepository.GetTicketOptionsAsync().
        /// Response Details: Success with the list; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the tickets.</returns>
        Task<ResultArgs> GetTicketOptionsAsync(int eventId);

        /// <summary>
        /// Returns the price preview of one order of a ticket.
        /// </summary>
        /// <remarks>
        /// Purpose: Show what an order costs with the discounts that apply today.
        /// Request Flow: DiscountController.GetPricePreview() -> IDiscountService.GetPricePreviewAsync() -> IDiscountRepository.GetPricePreviewAsync().
        /// Validation Details: PricePreviewQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: the preview, NotFound, or UnprocessableEntity for a quantity outside the tickets per order.
        /// Repository Interaction: Calls IDiscountRepository.GetPricePreviewAsync().
        /// Response Details: Success with the preview; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="query">The event, the ticket and the quantity.</param>
        /// <returns>ResultArgs containing the preview.</returns>
        Task<ResultArgs> GetPricePreviewAsync(PricePreviewQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a discount to a ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: DiscountController.SaveDiscount() -> IDiscountService.AddDiscountAsync() -> IDiscountRepository.AddDiscountAsync().
        /// Validation Details: DiscountDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message.
        /// Repository Interaction: Calls IDiscountRepository.AddDiscountAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The discount.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddDiscountAsync(int eventId, DiscountDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a discount of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: DiscountController.UpdateDiscount() -> IDiscountService.UpdateDiscountAsync() -> IDiscountRepository.UpdateDiscountAsync().
        /// Validation Details: DiscountDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message.
        /// Repository Interaction: Calls IDiscountRepository.UpdateDiscountAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <param name="input">The discount.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateDiscountAsync(int eventId, int id, DiscountDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a discount of an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a discount row.
        /// Request Flow: DiscountController.DeleteDiscount() -> IDiscountService.DeleteDiscountAsync() -> IDiscountRepository.DeleteDiscountAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message.
        /// Repository Interaction: Calls IDiscountRepository.DeleteDiscountAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteDiscountAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
