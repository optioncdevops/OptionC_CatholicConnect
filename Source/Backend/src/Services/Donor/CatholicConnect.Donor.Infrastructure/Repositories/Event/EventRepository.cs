namespace CatholicConnect.Donor.Infrastructure.Repositories.Event
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IEventRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Event_Manage through IDapperHandler with the names of Params. Every call passes @OrgId = UserContextData.OrganizationId
    ///   and @UserId = UserContextData.UserId; the procedure acts only on the events of that organisation and answers "not found" otherwise.
    /// </summary>
    public class EventRepository(IDapperHandler dapperHandler, UserContextData userContext): IEventRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event List.
        /// Request Flow: EventService.GetListAsync() -> EventRepository.GetListAsync() -> Donor.usp_Event_Manage.
        /// Validation Details: None; EventQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, paging, search, sort, the shown status and the start-date range.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of EventListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filters.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<EventListResult>> GetListAsync(EventQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scoped(DefaultNumber.Five);
            OrganizationRepository.AddPaging(parameters, query);
            parameters.Add(Params.Common.StatusId, query.StatusId, DbType.Byte);
            parameters.Add(Params.Common.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.Common.DateTo, query.DateTo, DbType.Date);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventManage, parameters, async grid => new PagedResult<EventListResult> { Items = [.. await grid.ReadAsync<EventListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one event with its items and images.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Form in edit mode.
        /// Request Flow: EventService.GetByIdAsync() -> EventRepository.GetByIdAsync() -> Donor.usp_Event_Manage.
        /// Validation Details: None.
        /// Business Logic: Result set 1 is the event (no row when it is not a not-deleted event of the organisation), 2 its items, 3 its images.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The event, or null.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>The event, or null.</returns>
        public async Task<EventDetailResult?> GetByIdAsync(int eventId)
        {
            var parameters = Scoped(DefaultNumber.Four);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<EventDetailResult>();
                var items = await grid.ReadAsync<EventItemResult>();
                var images = await grid.ReadAsync<EventImageResult>();
                if (header is not null)
                {
                    header.Items = [.. items];
                    header.Images = [.. images];
                }

                return header;
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Returns the stored file name of an image, for the download only.
        /// </summary>
        /// <remarks>
        /// Purpose: Event/GetImage.
        /// Request Flow: EventService.GetImageAsync() -> EventRepository.GetImageFileNameAsync() -> Donor.usp_Event_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token, the event and the image.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId 8 (DefaultNumber.Eight).
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The file name, or null.</returns>
        public async Task<StoredFileResult?> GetImageFileNameAsync(int eventId, int imageId)
        {
            var parameters = Scoped(DefaultNumber.Eight);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.EventImageId, imageId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<StoredFileResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Returns the organisation's fund-raising events for a picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The event selects of the donation screens.
        /// Request Flow: EventService.GetPickerAsync() -> EventRepository.GetPickerAsync() -> Donor.usp_Event_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token and the include-deleted switch.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId 9 (DefaultNumber.Nine).
        /// Response Details: The events by name.
        /// </remarks>
        /// <param name="includeDeleted">True to list deleted events too.</param>
        /// <returns>The events.</returns>
        public async Task<List<EventPickerResult>> GetPickerAsync(bool includeDeleted)
        {
            var parameters = Scoped(DefaultNumber.Nine);
            parameters.Add(Params.Common.IncludeDeleted, includeDeleted, DbType.Boolean);
            var rows = await dapperHandler.QueryAsync<EventPickerResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Returns the default date range of the event list: the earliest and latest start date of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The default Date From / Date To of the Event List filter.
        /// Request Flow: EventService.GetDateRangeAsync() -> EventRepository.GetDateRangeAsync() -> Donor.usp_Event_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token; the procedure aggregates the rows ActionId 5 lists with no filter.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId 10 (DefaultNumber.Ten) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The range; both dates null when the organisation has no event.
        /// </remarks>
        /// <returns>The range.</returns>
        public async Task<ListDateRangeResult> GetDateRangeAsync()
        {
            var parameters = Scoped(DefaultNumber.Ten);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<ListDateRangeResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return row ?? new ListDateRangeResult();
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an event with its items.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Event.
        /// Request Flow: EventService.CreateAsync() -> EventRepository.CreateAsync() -> Donor.usp_Event_Manage.
        /// Validation Details: None; EventCreateDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the trimmed fields and the items as StoredProcedure.EventItemListType.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, EventId).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<EventSaveResult> CreateAsync(EventCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.One);
            using var items = AddEventParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<EventSaveResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records a stored image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The image upload of the Event Form.
        /// Request Flow: EventService.UploadImageAsync() -> EventRepository.AddImageAsync() -> Donor.usp_Event_Manage.
        /// Validation Details: None; EventImageDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the event and the server-generated file name.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId 6 (DefaultNumber.Six).
        /// Response Details: The outcome row (Outcome, EventId, EventImageId).
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The outcome.</returns>
        public async Task<EventImageSaveResult> AddImageAsync(int eventId, string fileName)
        {
            var parameters = Scoped(DefaultNumber.Six);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Event.FileName, fileName, DbType.AnsiString, size: EventLimits.ImageFileNameLength);
            var outcome = await dapperHandler.QuerySingleAsync<EventImageSaveResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event and its whole item list.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Event.
        /// Request Flow: EventService.UpdateAsync() -> EventRepository.UpdateAsync() -> Donor.usp_Event_Manage.
        /// Validation Details: None; EventUpdateDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the event, the trimmed fields and the items as StoredProcedure.EventItemListType.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, EventId).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<EventSaveResult> UpdateAsync(EventUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.Two);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            using var items = AddEventParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<EventSaveResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an event (soft).
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of the Event List.
        /// Request Flow: EventService.DeleteAsync() -> EventRepository.DeleteAsync() -> Donor.usp_Event_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token and the event.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row (Outcome, EventId).
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>The outcome.</returns>
        public async Task<EventSaveResult> DeleteAsync(int eventId)
        {
            var parameters = Scoped(DefaultNumber.Three);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<EventSaveResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Deletes the row of an image and answers its file name.
        /// </summary>
        /// <remarks>
        /// Purpose: The image delete of the Event Form.
        /// Request Flow: EventService.DeleteImageAsync() -> EventRepository.DeleteImageAsync() -> Donor.usp_Event_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token, the event and the image.
        /// Repository Interaction: Donor.usp_Event_Manage ActionId 7 (DefaultNumber.Seven).
        /// Response Details: The outcome row (Outcome, EventId, FileName).
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The outcome.</returns>
        public async Task<EventImageDeleteResult> DeleteImageAsync(int eventId, int imageId)
        {
            var parameters = Scoped(DefaultNumber.Seven);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.EventImageId, imageId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<EventImageDeleteResult>(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// The parameters every call starts with: the action and the scope of the token (the organisation and the user).
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameters.</returns>
        private DynamicParameters Scoped(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Adds the event fields a create and an update share, typed like the columns of Donor.Event, and the items as the table type.
        /// </summary>
        /// <param name="parameters">The parameters to add to.</param>
        /// <param name="input">The validated form.</param>
        /// <returns>The item table, which the caller disposes after the call.</returns>
        private static DataTable AddEventParameters(DynamicParameters parameters, EventBaseDTO input)
        {
            parameters.Add(Params.Event.EventName, input.EventName.Trim(), DbType.String, size: EventLimits.NameMaxLength);
            parameters.Add(Params.Common.Description, input.Description.Trim(), DbType.String, size: EventLimits.DescriptionMaxLength);
            parameters.Add(Params.Event.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.Event.StartTime, input.StartTime, DbType.Time);
            parameters.Add(Params.Event.EndDate, input.EndDate, DbType.Date);
            parameters.Add(Params.Event.EndTime, input.EndTime, DbType.Time);
            parameters.Add(Params.Event.Location, input.Location.Trim(), DbType.String, size: EventLimits.LocationMaxLength);
            parameters.Add(Params.Event.IsFundRaising, input.IsFundRaising, DbType.Boolean);
            parameters.Add(Params.Event.TargetAmount, input.TargetAmount, DbType.Decimal, precision: 18, scale: EventLimits.MoneyDecimals);
            parameters.Add(Params.Common.StatusId, input.StatusId, DbType.Byte);
            parameters.Add(Params.Event.IsGlobalShare, input.IsGlobalShare, DbType.Boolean);

            var rows = new DataTable();
            rows.Columns.Add(nameof(EventItemDTO.ItemId), typeof(int));
            rows.Columns.Add(nameof(EventItemDTO.ItemName), typeof(string));
            rows.Columns.Add(nameof(EventItemDTO.RequiredQuantity), typeof(int));
            rows.Columns.Add(nameof(EventItemDTO.Purpose), typeof(string));
            rows.Columns.Add(nameof(EventItemDTO.DateFrom), typeof(DateTime));
            rows.Columns.Add(nameof(EventItemDTO.DateTo), typeof(DateTime));
            rows.Columns.Add(nameof(EventItemDTO.IsActive), typeof(bool));
            foreach (var item in input.Items)
            {
                string? purpose = string.IsNullOrWhiteSpace(item.Purpose) ? null : item.Purpose.Trim();
                rows.Rows.Add((object?)item.ItemId ?? DBNull.Value, item.ItemName.Trim(), item.RequiredQuantity, (object?)purpose ?? DBNull.Value, (object?)item.DateFrom?.Date ?? DBNull.Value, (object?)item.DateTo?.Date ?? DBNull.Value, item.IsActive);
            }

            parameters.Add(Params.Event.Items, rows.AsTableValuedParameter(StoredProcedure.EventItemListType));
            return rows;
        }

        #endregion Helpers
    }
}
