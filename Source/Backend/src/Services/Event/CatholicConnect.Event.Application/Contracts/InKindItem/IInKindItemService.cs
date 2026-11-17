namespace CatholicConnect.Event.Application.Contracts.InKindItem
{
    /// <summary>
    /// Service interface for the in-kind gift items of an event and their donor gifts in the Event microservice (the service's own tables, decision P8-1).
    /// Service Responsibility:
    /// - Declares the business operations of the In-Kind Gifts page; every method answers a ResultArgs with an explicit status code and a catalog message; the parish and
    ///   the user are the ones of the token.
    /// </summary>
    public interface IInKindItemService
    {
        #region GET Methods

        /// <summary>
        /// Returns the in-kind items of an event with the header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the In-Kind Gifts page.
        /// Request Flow: InKindItemController.GetInKindItems() -> IInKindItemService.GetInKindItemListAsync() -> IInKindItemRepository.GetInKindItemListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IInKindItemRepository.GetInKindItemListAsync().
        /// Response Details: Success with the list; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the list.</returns>
        Task<ResultArgs> GetInKindItemListAsync(int eventId);

        /// <summary>
        /// Returns one in-kind item of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit item form.
        /// Request Flow: InKindItemController.GetInKindItemById() -> IInKindItemService.GetInKindItemByIdAsync() -> IInKindItemRepository.GetInKindItemByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish, or an item that is not of the event, answers NotFound.
        /// Repository Interaction: Calls IInKindItemRepository.GetInKindItemByIdAsync().
        /// Response Details: Success with the form; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs containing the form.</returns>
        Task<ResultArgs> GetInKindItemByIdAsync(int eventId, int id);

        /// <summary>
        /// Returns one page of the donor gifts of an item.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the donor gifts dialog.
        /// Request Flow: InKindItemController.GetInKindGifts() -> IInKindItemService.GetInKindGiftListAsync() -> IInKindItemRepository.GetInKindGiftListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An item that is not of an event of the parish answers NotFound.
        /// Repository Interaction: Calls IInKindItemRepository.GetInKindGiftListAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The event, the item, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetInKindGiftListAsync(InKindGiftQueryDTO query);

        /// <summary>
        /// Returns one donor gift of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit gift form.
        /// Request Flow: InKindItemController.GetInKindGiftById() -> IInKindItemService.GetInKindGiftByIdAsync() -> IInKindItemRepository.GetInKindGiftByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A gift of another event or parish answers NotFound.
        /// Repository Interaction: Calls IInKindItemRepository.GetInKindGiftByIdAsync().
        /// Response Details: Success with the gift; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>ResultArgs containing the gift.</returns>
        Task<ResultArgs> GetInKindGiftByIdAsync(int eventId, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an in-kind item to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add item form.
        /// Request Flow: InKindItemController.SaveInKindItem() -> IInKindItemService.AddInKindItemAsync() -> IInKindItemRepository.AddInKindItemAsync().
        /// Validation Details: InKindItemDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome to a status code and catalog message.
        /// Repository Interaction: Calls IInKindItemRepository.AddInKindItemAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The item.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddInKindItemAsync(int eventId, InKindItemDTO input);

        /// <summary>
        /// Adds a donor gift to an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add gift form.
        /// Request Flow: InKindItemController.SaveInKindGift() -> IInKindItemService.AddInKindGiftAsync() -> IInKindItemRepository.AddInKindGiftAsync().
        /// Validation Details: InKindGiftDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome to a status code and catalog message.
        /// Repository Interaction: Calls IInKindItemRepository.AddInKindGiftAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="itemId">The item identifier.</param>
        /// <param name="input">The gift.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddInKindGiftAsync(int eventId, int itemId, InKindGiftDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit item form.
        /// Request Flow: InKindItemController.UpdateInKindItem() -> IInKindItemService.UpdateInKindItemAsync() -> IInKindItemRepository.UpdateInKindItemAsync().
        /// Validation Details: InKindItemDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome to a status code and catalog message.
        /// Repository Interaction: Calls IInKindItemRepository.UpdateInKindItemAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="input">The item.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateInKindItemAsync(int eventId, int id, InKindItemDTO input);

        /// <summary>
        /// Activates or deactivates an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: The activate / deactivate action of an item.
        /// Request Flow: InKindItemController.SetInKindItemActive() -> IInKindItemService.SetInKindItemActiveAsync() -> IInKindItemRepository.SetInKindItemActiveAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status code and catalog message.
        /// Repository Interaction: Calls IInKindItemRepository.SetInKindItemActiveAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="isActive">True to activate, false to deactivate.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetInKindItemActiveAsync(int eventId, int id, bool isActive);

        /// <summary>
        /// Updates a donor gift.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit gift form.
        /// Request Flow: InKindItemController.UpdateInKindGift() -> IInKindItemService.UpdateInKindGiftAsync() -> IInKindItemRepository.UpdateInKindGiftAsync().
        /// Validation Details: InKindGiftDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome to a status code and catalog message.
        /// Repository Interaction: Calls IInKindItemRepository.UpdateInKindGiftAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <param name="input">The gift.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateInKindGiftAsync(int eventId, int id, InKindGiftDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an in-kind item that has no gifts.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an item.
        /// Request Flow: InKindItemController.DeleteInKindItem() -> IInKindItemService.DeleteInKindItemAsync() -> IInKindItemRepository.DeleteInKindItemAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status code and catalog message; an item with gifts answers Conflict.
        /// Repository Interaction: Calls IInKindItemRepository.DeleteInKindItemAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteInKindItemAsync(int eventId, int id);

        /// <summary>
        /// Deletes a donor gift.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a gift.
        /// Request Flow: InKindItemController.DeleteInKindGift() -> IInKindItemService.DeleteInKindGiftAsync() -> IInKindItemRepository.DeleteInKindGiftAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status code and catalog message.
        /// Repository Interaction: Calls IInKindItemRepository.DeleteInKindGiftAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteInKindGiftAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
