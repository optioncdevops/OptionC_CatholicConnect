namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.LiturgyReading
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILiturgyReadingRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls ParishAcutis.usp_LiturgyReading_Manage through IDapperHandler; the dates travel as typed dates and the creator and updater columns come from
    ///   UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class LiturgyReadingRepository(IDapperHandler dapperHandler, UserContextData userContext): ILiturgyReadingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the readings for the grid.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the reading grid.
        /// Request Flow: ILiturgyReadingService.GetReadingListAsync() -> ILiturgyReadingRepository.GetReadingListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the optional date range as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of LiturgyReadingListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and date range values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<LiturgyReadingListResult>> GetReadingListAsync(LiturgyReadingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            parameters.Add(Params.LiturgyReading.FromDate, query.FromDate, DbType.Date);
            parameters.Add(Params.LiturgyReading.ToDate, query.ToDate, DbType.Date);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.LiturgyReadingManage, parameters, async grid => new PagedResult<LiturgyReadingListResult>
            {
                Items = [.. await grid.ReadAsync<LiturgyReadingListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the readings of a window of dates for the calendar view.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the calendar for the visible dates.
        /// Request Flow: ILiturgyReadingService.GetCalendarAsync() -> ILiturgyReadingRepository.GetCalendarAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Reads only the identifier, the date and the title of the readings from the first to the last date, both included, by date.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingManage with ActionId DefaultNumber.Six (calendar window) through IDapperHandler.QueryAsync.
        /// Response Details: The events of the window.
        /// </remarks>
        /// <param name="query">The window of dates.</param>
        /// <returns>The events of the window.</returns>
        public async Task<List<LiturgyReadingCalendarResult>> GetCalendarAsync(LiturgyCalendarQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.LiturgyReading.FromDate, query.From, DbType.Date);
            parameters.Add(Params.LiturgyReading.ToDate, query.To, DbType.Date);
            var events = await dapperHandler.QueryAsync<LiturgyReadingCalendarResult>(StoredProcedure.LiturgyReadingManage, parameters, CommandType.StoredProcedure);
            return [.. events];
        }

        /// <summary>
        /// Reads one reading with its nine content columns.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the reading popup and the edit form.
        /// Request Flow: ILiturgyReadingService.GetReadingByIdAsync() -> ILiturgyReadingRepository.GetReadingByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted reading is not found.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The reading, or null.
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>The reading or null.</returns>
        public async Task<LiturgyReadingResult?> GetReadingByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var reading = await dapperHandler.QueryFirstOrDefaultAsync<LiturgyReadingResult>(StoredProcedure.LiturgyReadingManage, parameters, CommandType.StoredProcedure);
            return reading;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ILiturgyReadingService.AddReadingAsync() -> ILiturgyReadingRepository.AddReadingAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy; the procedure refuses a date that already has a reading.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a negative LiturgyReadingSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new reading.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<LiturgyReadingSaveResult> AddReadingAsync(LiturgyReadingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.LiturgyReading.LiturgyDate, input.LiturgyDate, DbType.Date);
            parameters.Add(Params.LiturgyReading.LiturgyTitle, input.LiturgyTitle, DbType.String, size: LiturgyReadingLimits.TitleMaxLength);
            parameters.Add(Params.LiturgyReading.FirstReading, input.FirstReading, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.LiturgyReading.Psalms, input.Psalms, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.LiturgyReading.SecondReading, input.SecondReading, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.LiturgyReading.Alleluia, input.Alleluia, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.LiturgyReading.Gospel, input.Gospel, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.LiturgyReading.DayOfSpecial, input.DayOfSpecial, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.LiturgyReading.Notes, input.Notes, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<LiturgyReadingSaveResult>(StoredProcedure.LiturgyReadingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ILiturgyReadingService.UpdateReadingAsync() -> ILiturgyReadingRepository.UpdateReadingAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses a date that another reading already has.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a LiturgyReadingSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<LiturgyReadingSaveResult> UpdateReadingAsync(LiturgyReadingUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.LiturgyReading.LiturgyDate, input.LiturgyDate, DbType.Date);
            parameters.Add(Params.LiturgyReading.LiturgyTitle, input.LiturgyTitle, DbType.String, size: LiturgyReadingLimits.TitleMaxLength);
            parameters.Add(Params.LiturgyReading.FirstReading, input.FirstReading, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.LiturgyReading.Psalms, input.Psalms, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.LiturgyReading.SecondReading, input.SecondReading, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.LiturgyReading.Alleluia, input.Alleluia, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.LiturgyReading.Gospel, input.Gospel, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.LiturgyReading.DayOfSpecial, input.DayOfSpecial, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.LiturgyReading.Notes, input.Notes, DbType.String, size: LiturgyReadingLimits.TextSqlSize);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<LiturgyReadingSaveResult>(StoredProcedure.LiturgyReadingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid and the popup.
        /// Request Flow: ILiturgyReadingService.DeleteReadingAsync() -> ILiturgyReadingRepository.DeleteReadingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; a deleted reading frees its date.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a LiturgyReadingSaveStatus.
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<LiturgyReadingSaveResult> DeleteReadingAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<LiturgyReadingSaveResult>(StoredProcedure.LiturgyReadingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
