namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishNovenaRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls StoredProcedure.ParishNovenaManage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ParishNovenaRepository(IDapperHandler dapperHandler, UserContextData userContext): IParishNovenaRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish's own novenas.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of novenas on the Prayer Content tab.
        /// Request Flow: IParishNovenaService.GetParishNovenasAsync() -> IParishNovenaRepository.GetParishNovenasAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The procedure lists only rows of the caller's parish, filters, sorts and pages in SQL and returns the total count in the same call.
        /// Repository Interaction: Runs StoredProcedure.ParishNovenaManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ParishNovenaListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ParishNovenaListResult>> GetParishNovenasAsync(ParishNovenaQueryDTO query)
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
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishNovenaManage, parameters, async grid => new PagedResult<ParishNovenaListResult>
            {
                Items = [.. await grid.ReadAsync<ParishNovenaListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the novenas of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: IParishNovenaService.SaveParishNovenaAsync() -> IParishNovenaRepository.SaveParishNovenaAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure adds when the identifier is 0, else changes the row of the caller's parish, and stamps the audit columns with the caller.
        /// Repository Interaction: Runs StoredProcedure.ParishNovenaManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome in Result.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> SaveParishNovenaAsync(ParishNovenaDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: PrayerContentLimits.ShortTitleMaxLength);
            parameters.Add(Params.Common.StartDate, input.StartDate?.Date, DbType.Date);
            parameters.Add(Params.Common.EndDate, input.EndDate?.Date, DbType.Date);
            parameters.Add(Params.ParishNovena.Prayer, input.Prayer, DbType.String, size: PrayerContentLimits.PrayerMaxLength);
            parameters.Add(Params.ParishNovena.Note, input.Note, DbType.String, size: PrayerContentLimits.NoteMaxLength);
            parameters.Add(Params.ParishNovena.FeastNote, input.FeastNote, DbType.String, size: PrayerContentLimits.FeastNoteMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ParishNovenaManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the novenas of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: IParishNovenaService.DeleteParishNovenaAsync() -> IParishNovenaRepository.DeleteParishNovenaAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure soft-deletes only a row of the caller's parish.
        /// Repository Interaction: Runs StoredProcedure.ParishNovenaManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 in Result when deleted, 0 otherwise.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> DeleteParishNovenaAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ParishNovenaManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
