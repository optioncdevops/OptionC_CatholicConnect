namespace CatholicConnect.Event.Infrastructure.Repositories.Event
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IEventRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Event_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class EventRepository(IDapperHandler dapperHandler, UserContextData userContext): IEventRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the events of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Events grid and its tabs.
        /// Request Flow: IEventService.GetEventListAsync() -> EventRepository.GetEventListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the tab, paging, search and sort as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of EventListSummaryResult.
        /// </remarks>
        /// <param name="query">The tab, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<EventListSummaryResult>> GetEventListAsync(EventQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Event.Tab, query.Tab, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventManage, parameters, async grid => new PagedResult<EventListSummaryResult>
            {
                Items = [.. await grid.ReadAsync<EventListSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one event with its images.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: IEventService.GetEventByIdAsync() -> EventRepository.GetEventByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An event of another parish, or a deleted one, is not found.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The event, or null.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The event or null.</returns>
        public async Task<EventDetailResult?> GetEventByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventManage, parameters, async grid =>
            {
                var detail = await grid.ReadFirstOrDefaultAsync<EventDetailResult>();
                var images = await grid.ReadAsync<EventImageResult>();
                detail?.Images = [.. images];
                return detail;
            }, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads one page of the coordinator candidates (active users of the parish).
        /// </summary>
        /// <remarks>
        /// Purpose: The coordinator select of the event form.
        /// Request Flow: IEventService.GetCoordinatorListAsync() -> EventRepository.GetCoordinatorListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging and search as given.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.Eight (coordinators) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CoordinatorResult.
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CoordinatorResult>> GetCoordinatorListAsync(CoordinatorQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventManage, parameters, async grid => new PagedResult<CoordinatorResult>
            {
                Items = [.. await grid.ReadAsync<CoordinatorResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the lists of the event form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the event form in one call.
        /// Request Flow: IEventService.GetEventOptionsAsync() -> EventRepository.GetEventOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure seeds the default sets of the parish once and makes sure the Completed status exists.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.Nine (form options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The five lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<EventOptionsResult> GetEventOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventManage, parameters, async grid => new EventOptionsResult
            {
                Locations = [.. await grid.ReadAsync<EventLookupResult>()],
                Categories = [.. await grid.ReadAsync<EventLookupResult>()],
                EventTypes = [.. await grid.ReadAsync<EventLookupResult>()],
                Statuses = [.. await grid.ReadAsync<EventStatusOptionResult>()],
                TimeZones = [.. await grid.ReadAsync<string>()],
                Currencies = [.. await grid.ReadAsync<CurrencyOptionResult>()],
                DefaultCurrencyCode = await grid.ReadFirstAsync<string>()
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IEventService.AddEventAsync() -> EventRepository.AddEventAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Joins the date and time texts into the local date and time; the procedure converts them to UTC and applies the rules.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a negative EventSaveStatus.
        /// </remarks>
        /// <param name="input">The event.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<EventSaveResult> AddEventAsync(EventDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: EventLimits.NameMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: EventLimits.DescriptionMaxLength);
            parameters.Add(Params.Event.ModeOfEvent, input.ModeOfEvent, DbType.Byte);
            parameters.Add(Params.Event.NumberOfParticipants, input.NumberOfParticipants, DbType.Int32);
            parameters.Add(Params.Event.StartsAtLocal, ConversionHelper.ToDateTime($"{input.StartDate} {input.StartTime}", EventLimits.DateTimeFormat), DbType.DateTime2);
            parameters.Add(Params.Event.EndsAtLocal, ConversionHelper.ToDateTime($"{input.EndDate} {input.EndTime}", EventLimits.DateTimeFormat), DbType.DateTime2);
            parameters.Add(Params.Event.TimeZoneId, input.TimeZoneId, DbType.String, size: EventLimits.TimeZoneMaxLength);
            parameters.Add(Params.Event.LocationId, input.LocationId, DbType.Int32);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.EventTypeId, input.EventTypeId, DbType.Int32);
            parameters.Add(Params.Event.StatusId, input.StatusId, DbType.Int32);
            parameters.Add(Params.Event.CoordinatorUserId, input.CoordinatorUserId, DbType.Int32);
            parameters.Add(Params.Event.Tags, input.Tags, DbType.String, size: EventLimits.TagsMaxLength);
            parameters.Add(Params.Event.MeetingLink, input.MeetingLink, DbType.String, size: EventLimits.MeetingLinkMaxLength);
            parameters.Add(Params.Event.IsFundRaising, input.IsFundRaising, DbType.Boolean);
            parameters.Add(Params.Event.TargetAmount, input.TargetAmount, DbType.Decimal);
            parameters.Add(Params.Event.IsGlobalShare, input.IsGlobalShare, DbType.Boolean);
            parameters.Add(Params.Common.CurrencyCode, input.CurrencyCode, DbType.AnsiStringFixedLength, size: EventLimits.CurrencyCodeLength);
            var outcome = await dapperHandler.QuerySingleAsync<EventSaveResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Copies an event of the parish with its setup into a new Planned event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Copy action of the event view page.
        /// Request Flow: IEventService.CopyEventAsync() -> EventRepository.CopyEventAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The parish and the user are the signed-in user's (UserContextData), never values of the request.
        /// Repository Interaction: Runs StoredProcedure.EventCopy through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or 0 (not found) or a negative EventSaveStatus.
        /// </remarks>
        /// <param name="id">The identifier of the event to copy.</param>
        /// <returns>The outcome of the copy.</returns>
        public async Task<EventSaveResult> CopyEventAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<EventSaveResult>(StoredProcedure.EventCopy, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IEventService.UpdateEventAsync() -> EventRepository.UpdateEventAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Joins the date and time texts; the procedure refuses a Completed event, another parish's event and the broken rules.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or an EventSaveStatus.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The event.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<EventSaveResult> UpdateEventAsync(int id, EventDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: EventLimits.NameMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: EventLimits.DescriptionMaxLength);
            parameters.Add(Params.Event.ModeOfEvent, input.ModeOfEvent, DbType.Byte);
            parameters.Add(Params.Event.NumberOfParticipants, input.NumberOfParticipants, DbType.Int32);
            parameters.Add(Params.Event.StartsAtLocal, ConversionHelper.ToDateTime($"{input.StartDate} {input.StartTime}", EventLimits.DateTimeFormat), DbType.DateTime2);
            parameters.Add(Params.Event.EndsAtLocal, ConversionHelper.ToDateTime($"{input.EndDate} {input.EndTime}", EventLimits.DateTimeFormat), DbType.DateTime2);
            parameters.Add(Params.Event.TimeZoneId, input.TimeZoneId, DbType.String, size: EventLimits.TimeZoneMaxLength);
            parameters.Add(Params.Event.LocationId, input.LocationId, DbType.Int32);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.EventTypeId, input.EventTypeId, DbType.Int32);
            parameters.Add(Params.Event.StatusId, input.StatusId, DbType.Int32);
            parameters.Add(Params.Event.CoordinatorUserId, input.CoordinatorUserId, DbType.Int32);
            parameters.Add(Params.Event.Tags, input.Tags, DbType.String, size: EventLimits.TagsMaxLength);
            parameters.Add(Params.Event.MeetingLink, input.MeetingLink, DbType.String, size: EventLimits.MeetingLinkMaxLength);
            parameters.Add(Params.Event.IsFundRaising, input.IsFundRaising, DbType.Boolean);
            parameters.Add(Params.Event.TargetAmount, input.TargetAmount, DbType.Decimal);
            parameters.Add(Params.Event.IsGlobalShare, input.IsGlobalShare, DbType.Boolean);
            parameters.Add(Params.Common.CurrencyCode, input.CurrencyCode, DbType.AnsiStringFixedLength, size: EventLimits.CurrencyCodeLength);
            var outcome = await dapperHandler.QuerySingleAsync<EventSaveResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets the status of an event (the one write a Completed event accepts).
        /// </summary>
        /// <remarks>
        /// Purpose: The Status buttons of the edit page, including the reopen.
        /// Request Flow: IEventService.UpdateEventStatusAsync() -> EventRepository.UpdateEventStatusAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the status is of the parish and that Completed needs a started event.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.Six (set status) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or an EventSaveStatus.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The new status.</param>
        /// <returns>The outcome of the change.</returns>
        public async Task<EventSaveResult> UpdateEventStatusAsync(int id, EventStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Event.StatusId, input.StatusId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<EventSaveResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Updates the greetings of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Greetings card of the edit page.
        /// Request Flow: IEventService.UpdateGreetingsAsync() -> EventRepository.UpdateGreetingsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a Completed event.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.Seven (update greetings) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or an EventSaveStatus.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The two greetings.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<EventSaveResult> UpdateGreetingsAsync(int id, EventGreetingsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Event.Greeting1, input.Greeting1, DbType.String, size: EventLimits.GreetingMaxLength);
            parameters.Add(Params.Event.Greeting2, input.Greeting2, DbType.String, size: EventLimits.GreetingMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<EventSaveResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Archives an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Archives action of the Events grid.
        /// Request Flow: IEventService.ArchiveEventAsync() -> EventRepository.ArchiveEventAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The parish and the user are the signed-in user's (UserContextData), never values of the request.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.Ten through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0 when the event is not found.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<EventSaveResult> ArchiveEventAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<EventSaveResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Restores an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Restores action of the Events grid.
        /// Request Flow: IEventService.RestoreEventAsync() -> EventRepository.RestoreEventAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The parish and the user are the signed-in user's (UserContextData), never values of the request.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.Eleven through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0 when the event is not found.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<EventSaveResult> RestoreEventAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<EventSaveResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Soft-deletes an event of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IEventService.DeleteEventAsync() -> EventRepository.DeleteEventAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a Completed event and an event in use.
        /// Repository Interaction: Runs StoredProcedure.EventManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or an EventSaveStatus.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<EventSaveResult> DeleteEventAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<EventSaveResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
