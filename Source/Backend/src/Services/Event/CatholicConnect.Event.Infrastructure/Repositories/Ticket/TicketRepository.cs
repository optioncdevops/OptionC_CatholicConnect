namespace CatholicConnect.Event.Infrastructure.Repositories.Ticket
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ITicketRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Ticket_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class TicketRepository(IDapperHandler dapperHandler, UserContextData userContext): ITicketRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the tickets of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Tickets page.
        /// Request Flow: ITicketService.GetTicketListAsync() -> TicketRepository.GetTicketListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; the header, the page and the total count are read in one round trip; no header row (an event of
        /// another parish) answers null.
        /// Repository Interaction: Runs StoredProcedure.TicketManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A TicketPage, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        public async Task<TicketPage?> GetTicketListAsync(EventContentQueryDTO query)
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
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.TicketManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<TicketPage>();
                var items = await grid.ReadAsync<TicketResult>();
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
        /// Reads one ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: ITicketService.GetTicketByIdAsync() -> TicketRepository.GetTicketByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A ticket of another event or parish, or a deleted one, is not found.
        /// Repository Interaction: Runs StoredProcedure.TicketManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The ticket, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>The ticket, or null.</returns>
        public async Task<TicketResult?> GetTicketByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<TicketResult>(StoredProcedure.TicketManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the ticket types of the parish, seeding the default set once.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Ticket Type field of the ticket form.
        /// Request Flow: ITicketService.GetTicketTypesAsync() -> TicketRepository.GetTicketTypesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure copies the default ticket types to the parish on the first call and returns at most 500 rows by name.
        /// Repository Interaction: Runs StoredProcedure.TicketManage with ActionId DefaultNumber.Six (ticket types) through IDapperHandler.QueryAsync.
        /// Response Details: The ticket types.
        /// </remarks>
        /// <returns>The ticket types of the parish.</returns>
        public async Task<List<EventLookupResult>> GetTicketTypesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<EventLookupResult>(StoredProcedure.TicketManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a ticket to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ITicketService.AddTicketAsync() -> TicketRepository.AddTicketAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the sales date and time texts were validated before the action ran.
        /// Business Logic: The sales period is passed as the wall clock of the event (the procedure converts it to UTC with the event's time zone).
        /// Repository Interaction: Runs StoredProcedure.TicketManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<TicketingSaveResult> AddTicketAsync(int eventId, TicketDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Ticket.TicketName, input.TicketName.Trim(), DbType.String, size: TicketLimits.NameMaxLength);
            parameters.Add(Params.Common.IsPaid, input.IsPaid, DbType.Boolean);
            parameters.Add(Params.Ticket.Price, input.Price, DbType.Decimal);
            parameters.Add(Params.Common.Quantity, input.Quantity, DbType.Int32);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: TicketLimits.DescriptionMaxLength);
            parameters.Add(Params.Ticket.SalesStartLocal, ConversionHelper.ToDateTime($"{input.SalesStartDate} {input.SalesStartTime}", EventLimits.DateTimeFormat), DbType.DateTime2);
            parameters.Add(Params.Ticket.SalesEndLocal, ConversionHelper.ToDateTime($"{input.SalesEndDate} {input.SalesEndTime}", EventLimits.DateTimeFormat), DbType.DateTime2);
            parameters.Add(Params.Ticket.MinPerOrder, input.MinPerOrder, DbType.Int16);
            parameters.Add(Params.Ticket.MaxPerOrder, input.MaxPerOrder, DbType.Int16);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.TicketManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ITicketService.UpdateTicketAsync() -> TicketRepository.UpdateTicketAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The sales period is passed as the wall clock of the event; the procedure applies the rules and keeps the code.
        /// Repository Interaction: Runs StoredProcedure.TicketManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <param name="input">The ticket.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<TicketingSaveResult> UpdateTicketAsync(int eventId, int id, TicketDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Ticket.TicketName, input.TicketName.Trim(), DbType.String, size: TicketLimits.NameMaxLength);
            parameters.Add(Params.Common.IsPaid, input.IsPaid, DbType.Boolean);
            parameters.Add(Params.Ticket.Price, input.Price, DbType.Decimal);
            parameters.Add(Params.Common.Quantity, input.Quantity, DbType.Int32);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: TicketLimits.DescriptionMaxLength);
            parameters.Add(Params.Ticket.SalesStartLocal, ConversionHelper.ToDateTime($"{input.SalesStartDate} {input.SalesStartTime}", EventLimits.DateTimeFormat), DbType.DateTime2);
            parameters.Add(Params.Ticket.SalesEndLocal, ConversionHelper.ToDateTime($"{input.SalesEndDate} {input.SalesEndTime}", EventLimits.DateTimeFormat), DbType.DateTime2);
            parameters.Add(Params.Ticket.MinPerOrder, input.MinPerOrder, DbType.Int16);
            parameters.Add(Params.Ticket.MaxPerOrder, input.MaxPerOrder, DbType.Int16);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.TicketManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a ticket of an event and its discounts (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a ticket row.
        /// Request Flow: ITicketService.DeleteTicketAsync() -> TicketRepository.DeleteTicketAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock and the module switch, and flags the ticket and its live discounts deleted.
        /// Repository Interaction: Runs StoredProcedure.TicketManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<TicketingSaveResult> DeleteTicketAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.TicketManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
