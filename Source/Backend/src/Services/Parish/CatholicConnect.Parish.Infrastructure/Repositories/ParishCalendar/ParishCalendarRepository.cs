namespace CatholicConnect.Parish.Infrastructure.Repositories.ParishCalendar
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishCalendarRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_ParishCalendar_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ParishCalendarRepository(IDapperHandler dapperHandler, UserContextData userContext): IParishCalendarRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every entry of the signed-in user's parish in a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the month and list views of the Parish Calendar.
        /// Request Flow: IParishCalendarService.GetCalendarAsync() -> IParishCalendarRepository.GetCalendarAsync() -> SQL Server.
        /// Validation Details: None; ParishCalendarQueryDTOValidator limited the span to 62 days.
        /// Business Logic: The procedure joins the calendar items (a recurring item once per day it hits), the activities, meetings, worship services,
        /// rehearsals, the mass schedule of the parish and its mission parishes, and the readings, each with its category.
        /// Repository Interaction: Runs StoredProcedure.ParishCalendarManage with ActionId DefaultNumber.Five (calendar) through IDapperHandler.QueryAsync.
        /// Response Details: The entries by day and time.
        /// </remarks>
        /// <param name="query">The first and the last day.</param>
        /// <returns>The entries.</returns>
        public async Task<List<ParishCalendarEntryResult>> GetCalendarAsync(ParishCalendarQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.ParishCalendar.FromDate, query.FromDate, DbType.Date);
            parameters.Add(Params.ParishCalendar.ToDate, query.ToDate, DbType.Date);
            var entries = await dapperHandler.QueryAsync<ParishCalendarEntryResult>(StoredProcedure.ParishCalendarManage, parameters, CommandType.StoredProcedure);
            return [.. entries];
        }

        /// <summary>
        /// Reads the active categories of the calendar.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the category filters, the colour coding and the Category select of the item form.
        /// Request Flow: IParishCalendarService.GetCategoriesAsync() -> IParishCalendarRepository.GetCategoriesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The inactive categories (Parish Events) are left out by the procedure.
        /// Repository Interaction: Runs StoredProcedure.ParishCalendarManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryAsync.
        /// Response Details: The categories in display order.
        /// </remarks>
        /// <returns>The categories.</returns>
        public async Task<List<CalendarCategoryResult>> GetCategoriesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var categories = await dapperHandler.QueryAsync<CalendarCategoryResult>(StoredProcedure.ParishCalendarManage, parameters, CommandType.StoredProcedure);
            return [.. categories];
        }

        /// <summary>
        /// Reads one calendar item of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the details dialog and the edit form.
        /// Request Flow: IParishCalendarService.GetCalendarItemAsync() -> IParishCalendarRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An item of another parish or a deleted one is not found.
        /// Repository Interaction: Runs StoredProcedure.ParishCalendarManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The item, or null.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item, or null.</returns>
        public async Task<CalendarItemResult?> GetByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var item = await dapperHandler.QueryFirstOrDefaultAsync<CalendarItemResult>(StoredProcedure.ParishCalendarManage, parameters, CommandType.StoredProcedure);
            return item;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a calendar item to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add Item form.
        /// Request Flow: IParishCalendarService.AddCalendarItemAsync() -> IParishCalendarRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the category and the location conflict
        /// and stores an all-day item from the first second of its first day to the last second of its last.
        /// Repository Interaction: Runs StoredProcedure.ParishCalendarManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a CalendarItemSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<CalendarItemSaveResult> AddAsync(CalendarItemDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.ParishCalendar.CategoryId, input.CategoryId, DbType.Byte);
            parameters.Add(Params.ParishCalendar.Title, input.Title, DbType.String, size: ParishCalendarLimits.TitleMaxLength);
            parameters.Add(Params.ParishCalendar.Description, input.Description, DbType.String, size: ParishCalendarLimits.DescriptionMaxLength);
            parameters.Add(Params.ParishCalendar.Location, input.Location, DbType.String, size: ParishCalendarLimits.LocationMaxLength);
            parameters.Add(Params.ParishCalendar.Coordinator, input.Coordinator, DbType.String, size: ParishCalendarLimits.CoordinatorMaxLength);
            parameters.Add(Params.ParishCalendar.TargetAudience, input.TargetAudience, DbType.String, size: ParishCalendarLimits.AudienceMaxLength);
            parameters.Add(Params.ParishCalendar.IsAllDay, input.IsAllDay, DbType.Boolean);
            parameters.Add(Params.ParishCalendar.StartsAt, input.StartsAt, DbType.DateTime2);
            parameters.Add(Params.ParishCalendar.EndsAt, input.EndsAt, DbType.DateTime2);
            parameters.Add(Params.ParishCalendar.Recurrence, (byte)input.Recurrence, DbType.Byte);
            parameters.Add(Params.ParishCalendar.RecursUntil, input.RecursUntil, DbType.Date);
            parameters.Add(Params.ParishCalendar.ReminderMinutes, input.ReminderMinutes, DbType.Int32);
            parameters.Add(Params.ParishCalendar.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CalendarItemSaveResult>(StoredProcedure.ParishCalendarManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a calendar item of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IParishCalendarService.UpdateCalendarItemAsync() -> IParishCalendarRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure checks the row, the category and the location
        /// conflict (the row itself excluded).
        /// Repository Interaction: Runs StoredProcedure.ParishCalendarManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a CalendarItemSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<CalendarItemSaveResult> UpdateAsync(CalendarItemUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.ParishCalendar.CategoryId, input.CategoryId, DbType.Byte);
            parameters.Add(Params.ParishCalendar.Title, input.Title, DbType.String, size: ParishCalendarLimits.TitleMaxLength);
            parameters.Add(Params.ParishCalendar.Description, input.Description, DbType.String, size: ParishCalendarLimits.DescriptionMaxLength);
            parameters.Add(Params.ParishCalendar.Location, input.Location, DbType.String, size: ParishCalendarLimits.LocationMaxLength);
            parameters.Add(Params.ParishCalendar.Coordinator, input.Coordinator, DbType.String, size: ParishCalendarLimits.CoordinatorMaxLength);
            parameters.Add(Params.ParishCalendar.TargetAudience, input.TargetAudience, DbType.String, size: ParishCalendarLimits.AudienceMaxLength);
            parameters.Add(Params.ParishCalendar.IsAllDay, input.IsAllDay, DbType.Boolean);
            parameters.Add(Params.ParishCalendar.StartsAt, input.StartsAt, DbType.DateTime2);
            parameters.Add(Params.ParishCalendar.EndsAt, input.EndsAt, DbType.DateTime2);
            parameters.Add(Params.ParishCalendar.Recurrence, (byte)input.Recurrence, DbType.Byte);
            parameters.Add(Params.ParishCalendar.RecursUntil, input.RecursUntil, DbType.Date);
            parameters.Add(Params.ParishCalendar.ReminderMinutes, input.ReminderMinutes, DbType.Int32);
            parameters.Add(Params.ParishCalendar.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CalendarItemSaveResult>(StoredProcedure.ParishCalendarManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a calendar item of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the item details.
        /// Request Flow: IParishCalendarService.DeleteCalendarItemAsync() -> IParishCalendarRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; scoped to the parish.
        /// Repository Interaction: Runs StoredProcedure.ParishCalendarManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a CalendarItemSaveStatus.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<CalendarItemSaveResult> DeleteAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CalendarItemSaveResult>(StoredProcedure.ParishCalendarManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
