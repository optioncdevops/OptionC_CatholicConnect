namespace CatholicConnect.Donor.Infrastructure.Repositories.EventSetting
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IEventSettingRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_EventDonor_Manage ActionIds 4 to 6 through IDapperHandler with the names of Params. Every call passes @OrgId and
    ///   @UserId of UserContextData (legacy get-upcoming-event-details, GetAllevents and SaveEventFundstatus took the organisation from the
    ///   browser, defect 9); a save sends a typed list (Donor.EventSettingList) instead of positional comma lists (defect 18).
    /// </summary>
    public class EventSettingRepository(IDapperHandler dapperHandler, UserContextData userContext): IEventSettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the upcoming fund-raising events of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Upcoming Events (legacy get-upcoming-event-details).
        /// Request Flow: EventSettingService -> EventSettingRepository.GetUpcomingAsync() -> Donor.usp_EventDonor_Manage.
        /// Validation Details: None; UpcomingEventQueryDTOValidator ran before the action.
        /// Business Logic: Passes the organisation, the search, paging and sort; result set 1 the page, 2 the count.
        /// Repository Interaction: Donor.usp_EventDonor_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of UpcomingEventResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<UpcomingEventResult>> GetUpcomingAsync(UpcomingEventQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventDonorManage, parameters, async grid => new PagedResult<UpcomingEventResult> { Items = [.. await grid.ReadAsync<UpcomingEventResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of the Event Settings switches of the organisation's fund-raising events.
        /// </summary>
        /// <remarks>
        /// Purpose: Event Settings (legacy GetAllevents, Donor.GetEventInfo ActionId 2).
        /// Request Flow: EventSettingService -> EventSettingRepository.GetSettingsAsync() -> Donor.usp_EventDonor_Manage.
        /// Validation Details: None; EventSettingQueryDTOValidator ran before the action.
        /// Business Logic: Passes the organisation, the search, paging and sort; result set 1 the page, 2 the count.
        /// Repository Interaction: Donor.usp_EventDonor_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of EventSettingResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<EventSettingResult>> GetSettingsAsync(EventSettingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventDonorManage, parameters, async grid => new PagedResult<EventSettingResult> { Items = [.. await grid.ReadAsync<EventSettingResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the switches of events of the organisation (all or nothing).
        /// </summary>
        /// <remarks>
        /// Purpose: Update on Event Settings (legacy SaveEventFundstatus, Donor.UpdateEventFundStatus ActionId 3).
        /// Request Flow: EventSettingService -> EventSettingRepository.SaveSettingsAsync() -> Donor.usp_EventDonor_Manage.
        /// Validation Details: None; EventSettingSaveDTOValidator ran before the action.
        /// Business Logic: Passes the organisation and the switches as a Donor.EventSettingList; the procedure refuses the whole list when one
        /// event is not a fund-raising, not-deleted event of the organisation, else updates or inserts each row in one transaction.
        /// Repository Interaction: Donor.usp_EventDonor_Manage ActionId 6 (DefaultNumber.Six).
        /// Response Details: The outcome row (Outcome, SavedCount).
        /// </remarks>
        /// <param name="input">The switches.</param>
        /// <returns>The outcome row.</returns>
        public async Task<EventSettingSaveResult> SaveSettingsAsync(EventSettingSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var rows = new DataTable();
            rows.Columns.Add(nameof(EventSettingLineDTO.EventId), typeof(int));
            rows.Columns.Add(nameof(EventSettingLineDTO.IsShowRaised), typeof(bool));
            rows.Columns.Add(nameof(EventSettingLineDTO.IsEventSurvey), typeof(bool));
            foreach (var line in input.Settings)
            {
                rows.Rows.Add(line.EventId, line.IsShowRaised, line.IsEventSurvey);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.EventSetting.Settings, rows.AsTableValuedParameter(StoredProcedure.EventSettingListType));
            var outcome = await dapperHandler.QuerySingleAsync<EventSettingSaveResult>(StoredProcedure.EventDonorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
