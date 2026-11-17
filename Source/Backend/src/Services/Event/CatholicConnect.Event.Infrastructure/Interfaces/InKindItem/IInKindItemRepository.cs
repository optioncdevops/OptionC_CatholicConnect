namespace CatholicConnect.Event.Infrastructure.Interfaces.InKindItem
{
    /// <summary>
    /// Repository interface of the in-kind gift items of an event and their donor gifts (Event.usp_InKindItem_Manage, script 117; the Event service's own tables,
    /// decision P8-1).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by InKindItemService; the parish and the user come from UserContextData, never from the caller.
    /// </summary>
    public interface IInKindItemRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the in-kind items of an event with the header.
        /// </summary>
        /// <remarks>
        /// Purpose: The In-Kind Gifts page. Request Flow: IInKindItemService -> IInKindItemRepository.GetInKindItemListAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: At most 200, by name, received quantities computed. Repository Interaction: StoredProcedure.InKindItemManage, ActionId DefaultNumber.Five.
        /// Response Details: The list, or null when the event is not of the parish.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The list, or null.</returns>
        Task<InKindItemListResult?> GetInKindItemListAsync(int eventId);

        /// <summary>
        /// Reads one in-kind item of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form. Request Flow: IInKindItemService -> IInKindItemRepository.GetInKindItemByIdAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: An item of another event or parish is not returned. Repository Interaction: StoredProcedure.InKindItemManage, ActionId DefaultNumber.Four.
        /// Response Details: The form, or null when the event is not of the parish.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>The form, or null.</returns>
        Task<InKindItemFormResult?> GetInKindItemByIdAsync(int eventId, int id);

        /// <summary>
        /// Reads one page of the donor gifts of an item.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor gifts dialog (legacy "View In Kind Gifts"). Request Flow: IInKindItemService -> IInKindItemRepository.GetInKindGiftListAsync() -> SQL Server.
        /// Business Logic: Paged, sorted and searched in SQL. Repository Interaction: StoredProcedure.InKindItemManage, ActionId DefaultNumber.Eleven.
        /// Response Details: The page, or null when the item is not of an event of the parish.
        /// </remarks>
        /// <param name="query">The event, the item, paging, search and sort values.</param>
        /// <returns>The page, or null.</returns>
        Task<InKindGiftPage?> GetInKindGiftListAsync(InKindGiftQueryDTO query);

        /// <summary>
        /// Reads one donor gift of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The gift edit form. Request Flow: IInKindItemService -> IInKindItemRepository.GetInKindGiftByIdAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: A gift of another event or parish is not returned. Repository Interaction: StoredProcedure.InKindItemManage, ActionId DefaultNumber.Ten.
        /// Response Details: The gift, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>The gift, or null.</returns>
        Task<InKindGiftResult?> GetInKindGiftByIdAsync(int eventId, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add item form. Request Flow: IInKindItemService -> IInKindItemRepository.AddInKindItemAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: The procedure checks the event, the lock, the switch, the unique name and the limit. Repository Interaction: InKindItemManage, ActionId One.
        /// Response Details: The outcome row: the new id, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The item.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddInKindItemAsync(int eventId, InKindItemDTO input);

        /// <summary>
        /// Inserts a donor gift of an item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add gift form. Request Flow: IInKindItemService -> IInKindItemRepository.AddInKindGiftAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: The procedure checks the event, the lock, the switch, the item, that it is active and the date. Repository Interaction: InKindItemManage, ActionId Seven.
        /// Response Details: The outcome row: the new id, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="itemId">The item identifier.</param>
        /// <param name="input">The gift.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddInKindGiftAsync(int eventId, int itemId, InKindGiftDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit item form. Request Flow: IInKindItemService -> IInKindItemRepository.UpdateInKindItemAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: As the insert without the limit. Repository Interaction: InKindItemManage, ActionId Two. Response Details: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="input">The item.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> UpdateInKindItemAsync(int eventId, int id, InKindItemDTO input);

        /// <summary>
        /// Activates or deactivates an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: The activate / deactivate action of an item. Request Flow: IInKindItemService -> IInKindItemRepository.SetInKindItemActiveAsync() -> SQL Server.
        /// Business Logic: An inactive item takes no new gift. Repository Interaction: InKindItemManage, ActionId Six. Response Details: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="isActive">True to activate, false to deactivate.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> SetInKindItemActiveAsync(int eventId, int id, bool isActive);

        /// <summary>
        /// Updates a donor gift.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit gift form. Request Flow: IInKindItemService -> IInKindItemRepository.UpdateInKindGiftAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: The item of a gift does not change. Repository Interaction: InKindItemManage, ActionId Eight. Response Details: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <param name="input">The gift.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> UpdateInKindGiftAsync(int eventId, int id, InKindGiftDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an in-kind item that has no gifts.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an item. Request Flow: IInKindItemService -> IInKindItemRepository.DeleteInKindItemAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: An item with gifts is refused (deactivate it instead). Repository Interaction: InKindItemManage, ActionId Three. Response Details: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> DeleteInKindItemAsync(int eventId, int id);

        /// <summary>
        /// Deletes a donor gift.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a gift. Request Flow: IInKindItemService -> IInKindItemRepository.DeleteInKindGiftAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Hard delete after the event and lock checks. Repository Interaction: InKindItemManage, ActionId Nine. Response Details: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> DeleteInKindGiftAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
