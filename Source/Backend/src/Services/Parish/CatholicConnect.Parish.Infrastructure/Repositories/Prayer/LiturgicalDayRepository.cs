namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILiturgicalDayRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls StoredProcedure.LiturgicalDayManage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class LiturgicalDayRepository(IDapperHandler dapperHandler, UserContextData userContext): ILiturgicalDayRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish's own liturgical days.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of liturgical days on the Prayer Content tab.
        /// Request Flow: ILiturgicalDayService.GetLiturgicalDaysAsync() -> ILiturgicalDayRepository.GetLiturgicalDaysAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The procedure lists only rows of the caller's parish, filters, sorts and pages in SQL and returns the total count in the same call.
        /// Repository Interaction: Runs StoredProcedure.LiturgicalDayManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of LiturgicalDayListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<LiturgicalDayListResult>> GetLiturgicalDaysAsync(LiturgicalDayQueryDTO query)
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
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.LiturgicalDayManage, parameters, async grid => new PagedResult<LiturgicalDayListResult>
            {
                Items = [.. await grid.ReadAsync<LiturgicalDayListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the liturgical days of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: ILiturgicalDayService.SaveLiturgicalDayAsync() -> ILiturgicalDayRepository.SaveLiturgicalDayAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure adds when the identifier is 0, else changes the row of the caller's parish, and stamps the audit columns with the caller.
        /// Repository Interaction: Runs StoredProcedure.LiturgicalDayManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome in Result.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> SaveLiturgicalDayAsync(LiturgicalDayDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.DayDate, input.DayDate?.Date, DbType.Date);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: PrayerContentLimits.TitleMaxLength);
            parameters.Add(Params.LiturgicalDay.ShortName, input.ShortName, DbType.String, size: PrayerContentLimits.ShortNameMaxLength);
            parameters.Add(Params.LiturgicalDay.Season, input.Season, DbType.String, size: PrayerContentLimits.SeasonMaxLength);
            parameters.Add(Params.LiturgicalDay.Colour, input.Colour, DbType.String, size: PrayerContentLimits.ColourMaxLength);
            parameters.Add(Params.LiturgicalDay.Quote, input.Quote, DbType.String, size: PrayerContentLimits.QuoteMaxLength);
            parameters.Add(Params.LiturgicalDay.QuoteSource, input.QuoteSource, DbType.String, size: PrayerContentLimits.QuoteSourceMaxLength);
            parameters.Add(Params.LiturgicalDay.Details, input.Details, DbType.String, size: PrayerContentLimits.DetailsMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.LiturgicalDayManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the liturgical days of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: ILiturgicalDayService.DeleteLiturgicalDayAsync() -> ILiturgicalDayRepository.DeleteLiturgicalDayAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure soft-deletes only a row of the caller's parish.
        /// Repository Interaction: Runs StoredProcedure.LiturgicalDayManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 in Result when deleted, 0 otherwise.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> DeleteLiturgicalDayAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.LiturgicalDayManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
