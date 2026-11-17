namespace CatholicConnect.Event.Infrastructure.Repositories.InKindItem
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInKindItemRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_InKindItem_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer. The tables are the
    ///   Event service's own (decision P8-1): no Donor table is read or written.
    /// </summary>
    public class InKindItemRepository(IDapperHandler dapperHandler, UserContextData userContext): IInKindItemRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the in-kind items of an event with the header.
        /// </summary>
        /// <remarks>
        /// Purpose: The In-Kind Gifts page.
        /// Request Flow: IInKindItemService.GetInKindItemListAsync() -> InKindItemRepository.GetInKindItemListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The header and the items (at most 200, by name) are read in one round trip; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.InKindItemManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An InKindItemListResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The list, or null when the event is not of the parish.</returns>
        public async Task<InKindItemListResult?> GetInKindItemListAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var list = await dapperHandler.QueryMultipleAsync(StoredProcedure.InKindItemManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<InKindItemListResult>();
                var items = grid.IsConsumed ? [] : await grid.ReadAsync<InKindItemResult>();
                header?.Items = [.. items];
                return header;
            }, CommandType.StoredProcedure);
            return list;
        }

        /// <summary>
        /// Reads one in-kind item of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: IInKindItemService.GetInKindItemByIdAsync() -> InKindItemRepository.GetInKindItemByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Maps the header and the item (null for id 0 or an item of another event); no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.InKindItemManage with ActionId DefaultNumber.Four (item by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An InKindItemFormResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>The form, or null when the event is not of the parish.</returns>
        public async Task<InKindItemFormResult?> GetInKindItemByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.InKindItemManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<InKindItemFormResult>();
                var item = grid.IsConsumed ? null : await grid.ReadFirstOrDefaultAsync<InKindItemResult>();
                header?.Item = item;
                return header;
            }, CommandType.StoredProcedure);
            return form;
        }

        /// <summary>
        /// Reads one page of the donor gifts of an item.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor gifts dialog (the legacy "View In Kind Gifts" modal).
        /// Request Flow: IInKindItemService.GetInKindGiftListAsync() -> InKindItemRepository.GetInKindGiftListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; the header, the page and the count are read in one round trip; no header row (an item that is not
        /// of an event of the parish) answers null.
        /// Repository Interaction: Runs StoredProcedure.InKindItemManage with ActionId DefaultNumber.Eleven (gifts of an item) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An InKindGiftPage, or null.
        /// </remarks>
        /// <param name="query">The event, the item, paging, search and sort values.</param>
        /// <returns>The page, or null when the item is not of the event.</returns>
        public async Task<InKindGiftPage?> GetInKindGiftListAsync(InKindGiftQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.InKindItem.ItemId, query.ItemId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.InKindItemManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<InKindGiftPage>();
                var items = await grid.ReadAsync<InKindGiftResult>();
                int total = await grid.ReadSingleAsync<int>();
                header?.Items = [.. items];
                header?.TotalCount = total;
                header?.PageNumber = query.PageNumber;
                header?.PageSize = query.PageSize;
                return header;
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one donor gift of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The gift edit form.
        /// Request Flow: IInKindItemService.GetInKindGiftByIdAsync() -> InKindItemRepository.GetInKindGiftByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A gift of another event, or of an event of another parish, is not found.
        /// Repository Interaction: Runs StoredProcedure.InKindItemManage with ActionId DefaultNumber.Ten (gift by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The gift, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>The gift, or null.</returns>
        public async Task<InKindGiftResult?> GetInKindGiftByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<InKindGiftResult>(StoredProcedure.InKindItemManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add item form.
        /// Request Flow: IInKindItemService.AddInKindItemAsync() -> InKindItemRepository.AddInKindItemAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the event, the Completed lock, the In-Kind Gifts switch, the unique name and the 200-item limit; a new item is active.
        /// Repository Interaction: Runs StoredProcedure.InKindItemManage with ActionId DefaultNumber.One (insert item) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The item.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddInKindItemAsync(int eventId, InKindItemDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: InKindLimits.ItemNameMaxLength);
            parameters.Add(Params.InKindItem.RequiredQuantity, input.RequiredQuantity, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.InKindItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Inserts a donor gift of an item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add gift form.
        /// Request Flow: IInKindItemService.AddInKindGiftAsync() -> InKindItemRepository.AddInKindGiftAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the date was validated as yyyy-MM-dd.
        /// Business Logic: The procedure checks the event, the Completed lock, the switch, the item, that it is active and that the date is not in the future.
        /// Repository Interaction: Runs StoredProcedure.InKindItemManage with ActionId DefaultNumber.Seven (insert gift) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="itemId">The item identifier.</param>
        /// <param name="input">The gift.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddInKindGiftAsync(int eventId, int itemId, InKindGiftDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.InKindItem.ItemId, itemId, DbType.Int32);
            parameters.Add(Params.InKindItem.DonorName, input.DonorName, DbType.String, size: InKindLimits.DonorNameMaxLength);
            parameters.Add(Params.InKindItem.DonorRole, input.DonorRole, DbType.String, size: InKindLimits.DonorRoleMaxLength);
            parameters.Add(Params.Common.Quantity, input.Quantity, DbType.Int32);
            parameters.Add(Params.InKindItem.GiftDate, ConversionHelper.ToDateOnlyNull(input.GiftDate, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.InKindItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit item form.
        /// Request Flow: IInKindItemService.UpdateInKindItemAsync() -> InKindItemRepository.UpdateInKindItemAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: As the insert without the limit; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InKindItemManage with ActionId DefaultNumber.Two (update item) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="input">The item.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> UpdateInKindItemAsync(int eventId, int id, InKindItemDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: InKindLimits.ItemNameMaxLength);
            parameters.Add(Params.InKindItem.RequiredQuantity, input.RequiredQuantity, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.InKindItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Activates or deactivates an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: The activate / deactivate action of an item (the legacy deactivate-donation-inkind-detailsById).
        /// Request Flow: IInKindItemService.SetInKindItemActiveAsync() -> InKindItemRepository.SetInKindItemActiveAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An inactive item takes no new gift; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InKindItemManage with ActionId DefaultNumber.Six (set active) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="isActive">True to activate, false to deactivate.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> SetInKindItemActiveAsync(int eventId, int id, bool isActive)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.InKindItem.IsActive, isActive, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.InKindItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Updates a donor gift.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit gift form.
        /// Request Flow: IInKindItemService.UpdateInKindGiftAsync() -> InKindItemRepository.UpdateInKindGiftAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the date was validated as yyyy-MM-dd.
        /// Business Logic: The item of a gift does not change; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InKindItemManage with ActionId DefaultNumber.Eight (update gift) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <param name="input">The gift.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> UpdateInKindGiftAsync(int eventId, int id, InKindGiftDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.InKindItem.DonorName, input.DonorName, DbType.String, size: InKindLimits.DonorNameMaxLength);
            parameters.Add(Params.InKindItem.DonorRole, input.DonorRole, DbType.String, size: InKindLimits.DonorRoleMaxLength);
            parameters.Add(Params.Common.Quantity, input.Quantity, DbType.Int32);
            parameters.Add(Params.InKindItem.GiftDate, ConversionHelper.ToDateOnlyNull(input.GiftDate, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.InKindItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an in-kind item that has no gifts.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an item.
        /// Request Flow: IInKindItemService.DeleteInKindItemAsync() -> InKindItemRepository.DeleteInKindItemAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Hard delete after the event and lock checks; an item with gifts is refused (decision P8-9).
        /// Repository Interaction: Runs StoredProcedure.InKindItemManage with ActionId DefaultNumber.Three (delete item) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> DeleteInKindItemAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.InKindItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Deletes a donor gift.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a gift.
        /// Request Flow: IInKindItemService.DeleteInKindGiftAsync() -> InKindItemRepository.DeleteInKindGiftAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Hard delete after the event, Completed lock and switch checks.
        /// Repository Interaction: Runs StoredProcedure.InKindItemManage with ActionId DefaultNumber.Nine (delete gift) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> DeleteInKindGiftAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.InKindItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
