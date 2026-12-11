namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishDailyReadingRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls StoredProcedure.ParishDailyReadingManage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ParishDailyReadingRepository(IDapperHandler dapperHandler, UserContextData userContext): IParishDailyReadingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish's own daily readings.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of daily readings on the Prayer Content tab.
        /// Request Flow: IParishDailyReadingService.GetParishDailyReadingsAsync() -> IParishDailyReadingRepository.GetParishDailyReadingsAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The procedure lists only rows of the caller's parish, filters, sorts and pages in SQL and returns the total count in the same call.
        /// Repository Interaction: Runs StoredProcedure.ParishDailyReadingManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ParishDailyReadingListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ParishDailyReadingListResult>> GetParishDailyReadingsAsync(ParishDailyReadingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishDailyReadingManage, parameters, async grid => new PagedResult<ParishDailyReadingListResult>
            {
                Items = [.. await grid.ReadAsync<ParishDailyReadingListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the daily readings of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: IParishDailyReadingService.SaveParishDailyReadingAsync() -> IParishDailyReadingRepository.SaveParishDailyReadingAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure adds when the identifier is 0, else changes the row of the caller's parish, and stamps the audit columns with the caller.
        /// Repository Interaction: Runs StoredProcedure.ParishDailyReadingManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome in Result.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> SaveParishDailyReadingAsync(ParishDailyReadingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.ParishDailyReading.ReadingDate, input.ReadingDate?.Date, DbType.Date);
            parameters.Add(Params.Common.Kind, input.Kind, DbType.Int32);
            parameters.Add(Params.ParishDailyReading.Reference, input.Reference, DbType.String, size: PrayerContentLimits.ReferenceMaxLength);
            parameters.Add(Params.ParishDailyReading.Summary, input.Summary, DbType.String, size: PrayerContentLimits.SummaryMaxLength);
            parameters.Add(Params.ParishDailyReading.Text, input.Text, DbType.String, size: PrayerContentLimits.ReadingTextMaxLength);
            parameters.Add(Params.ParishDailyReading.TextNote, input.TextNote, DbType.String, size: PrayerContentLimits.TextNoteMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ParishDailyReadingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the daily readings of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: IParishDailyReadingService.DeleteParishDailyReadingAsync() -> IParishDailyReadingRepository.DeleteParishDailyReadingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure soft-deletes only a row of the caller's parish.
        /// Repository Interaction: Runs StoredProcedure.ParishDailyReadingManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 in Result when deleted, 0 otherwise.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> DeleteParishDailyReadingAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ParishDailyReadingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
