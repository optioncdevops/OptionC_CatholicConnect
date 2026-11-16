namespace CatholicConnect.Event.Infrastructure.Repositories.Discount
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDiscountRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Discount_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class DiscountRepository(IDapperHandler dapperHandler, UserContextData userContext): IDiscountRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the discounts of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Discounts page.
        /// Request Flow: IDiscountService.GetDiscountListAsync() -> DiscountRepository.GetDiscountListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; the header, the page and the total count are read in one round trip; no header row (an event of
        /// another parish) answers null.
        /// Repository Interaction: Runs StoredProcedure.DiscountManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An EventContentPage of DiscountResult, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        public async Task<EventContentPage<DiscountResult>?> GetDiscountListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DiscountManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<EventContentPage<DiscountResult>>();
                var items = await grid.ReadAsync<DiscountResult>();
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
        /// Reads one discount of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IDiscountService.GetDiscountByIdAsync() -> DiscountRepository.GetDiscountByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A discount of another event or parish, or a deleted one, is not found.
        /// Repository Interaction: Runs StoredProcedure.DiscountManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The discount, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>The discount, or null.</returns>
        public async Task<DiscountResult?> GetDiscountByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<DiscountResult>(StoredProcedure.DiscountManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the live tickets of an event for the Ticket field of the discount form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Ticket field of the discount form.
        /// Request Flow: IDiscountService.GetTicketOptionsAsync() -> DiscountRepository.GetTicketOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An event of another parish has no row; an event holds at most 50 tickets.
        /// Repository Interaction: Runs StoredProcedure.DiscountManage with ActionId DefaultNumber.Six (ticket options) through IDapperHandler.QueryAsync.
        /// Response Details: The tickets, by name.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The tickets of the event.</returns>
        public async Task<List<TicketOptionResult>> GetTicketOptionsAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<TicketOptionResult>(StoredProcedure.DiscountManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Computes the price preview of one order of a ticket.
        /// </summary>
        /// <remarks>
        /// Purpose: Show what an order of a ticket costs with the discounts that apply today.
        /// Request Flow: IDiscountService.GetPricePreviewAsync() -> DiscountRepository.GetPricePreviewAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The procedure computes the amounts on the server clock and the event's time zone.
        /// Repository Interaction: Runs StoredProcedure.DiscountManage with ActionId DefaultNumber.Seven (price preview) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The preview row with its outcome code.
        /// </remarks>
        /// <param name="query">The event, the ticket and the quantity.</param>
        /// <returns>The preview row.</returns>
        public async Task<PricePreviewResult> GetPricePreviewAsync(PricePreviewQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.TicketId, query.TicketId, DbType.Int32);
            parameters.Add(Params.Common.Quantity, query.Quantity, DbType.Int32);
            var row = await dapperHandler.QuerySingleAsync<PricePreviewResult>(StoredProcedure.DiscountManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a discount to a ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IDiscountService.AddDiscountAsync() -> DiscountRepository.AddDiscountAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the date texts were validated before the action ran.
        /// Business Logic: The procedure trims the code, keeps only the fields of the offer type and applies the rules.
        /// Repository Interaction: Runs StoredProcedure.DiscountManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The discount.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<TicketingSaveResult> AddDiscountAsync(int eventId, DiscountDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.TicketId, input.TicketId, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: DiscountLimits.CodeMaxLength);
            parameters.Add(Params.Discount.OfferType, input.OfferType, DbType.Byte);
            parameters.Add(Params.Discount.BuyQuantity, input.BuyQuantity, DbType.Int16);
            parameters.Add(Params.Discount.GetQuantity, input.GetQuantity, DbType.Int16);
            parameters.Add(Params.Discount.Value, input.Value, DbType.Decimal);
            parameters.Add(Params.Discount.AppliesTo, input.AppliesTo, DbType.Byte);
            parameters.Add(Params.Discount.TicketNumbers, input.TicketNumbers, DbType.String, size: DiscountLimits.TicketNumbersMaxLength);
            parameters.Add(Params.Discount.ValidFrom, ConversionHelper.ToDateOnlyNull(input.ValidFrom, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Discount.ValidTo, ConversionHelper.ToDateOnlyNull(input.ValidTo, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Discount.UsageLimit, input.UsageLimit, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.DiscountManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a discount of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IDiscountService.UpdateDiscountAsync() -> DiscountRepository.UpdateDiscountAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure applies the rules of the add and replaces the ranges of the discount.
        /// Repository Interaction: Runs StoredProcedure.DiscountManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <param name="input">The discount.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<TicketingSaveResult> UpdateDiscountAsync(int eventId, int id, DiscountDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.TicketId, input.TicketId, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: DiscountLimits.CodeMaxLength);
            parameters.Add(Params.Discount.OfferType, input.OfferType, DbType.Byte);
            parameters.Add(Params.Discount.BuyQuantity, input.BuyQuantity, DbType.Int16);
            parameters.Add(Params.Discount.GetQuantity, input.GetQuantity, DbType.Int16);
            parameters.Add(Params.Discount.Value, input.Value, DbType.Decimal);
            parameters.Add(Params.Discount.AppliesTo, input.AppliesTo, DbType.Byte);
            parameters.Add(Params.Discount.TicketNumbers, input.TicketNumbers, DbType.String, size: DiscountLimits.TicketNumbersMaxLength);
            parameters.Add(Params.Discount.ValidFrom, ConversionHelper.ToDateOnlyNull(input.ValidFrom, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Discount.ValidTo, ConversionHelper.ToDateOnlyNull(input.ValidTo, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Discount.UsageLimit, input.UsageLimit, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.DiscountManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a discount of an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a discount row.
        /// Request Flow: IDiscountService.DeleteDiscountAsync() -> DiscountRepository.DeleteDiscountAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock and the module switch, and flags the row deleted.
        /// Repository Interaction: Runs StoredProcedure.DiscountManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<TicketingSaveResult> DeleteDiscountAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.DiscountManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
