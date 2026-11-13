namespace CatholicConnect.Parish.Infrastructure.Repositories.DailyReading
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDailyReadingRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_DailyReading_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class DailyReadingRepository(IDapperHandler dapperHandler, UserContextData userContext): IDailyReadingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the daily readings of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Daily Reading grid.
        /// Request Flow: IDailyReadingService.GetReadingsAsync() -> IDailyReadingRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the paging, search and sort as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.DailyReadingManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DailyReadingListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<DailyReadingListResult>> GetListAsync(DailyReadingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DailyReadingManage, parameters, async grid => new PagedResult<DailyReadingListResult>
            {
                Items = [.. await grid.ReadAsync<DailyReadingListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one daily reading of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IDailyReadingService.GetReadingAsync() -> IDailyReadingRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A reading of another parish is not found (the legacy read by bare id).
        /// Repository Interaction: Runs StoredProcedure.DailyReadingManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The reading, or null.
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>The reading, or null.</returns>
        public async Task<DailyReadingResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var reading = await dapperHandler.QueryFirstOrDefaultAsync<DailyReadingResult>(StoredProcedure.DailyReadingManage, parameters, CommandType.StoredProcedure);
            return reading;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a daily reading to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IDailyReadingService.AddReadingAsync() -> IDailyReadingRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the title in the parish.
        /// Repository Interaction: Runs StoredProcedure.DailyReadingManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a WorshipContentSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipContentSaveResult> AddAsync(DailyReadingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            AddReadingParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipContentSaveResult>(StoredProcedure.DailyReadingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a daily reading of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IDailyReadingService.UpdateReadingAsync() -> IDailyReadingRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.DailyReadingManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipContentSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipContentSaveResult> UpdateAsync(DailyReadingUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddReadingParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipContentSaveResult>(StoredProcedure.DailyReadingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a daily reading of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IDailyReadingService.DeleteReadingAsync() -> IDailyReadingRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy (the legacy deleted by bare id).
        /// Repository Interaction: Runs StoredProcedure.DailyReadingManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipContentSaveStatus.
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipContentSaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipContentSaveResult>(StoredProcedure.DailyReadingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the parish of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Adds the columns an add and an update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddReadingParameters(DynamicParameters parameters, DailyReadingDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.DailyReading.Title, input.Title, DbType.String, size: DailyReadingLimits.TitleMaxLength);
            parameters.Add(Params.DailyReading.ReadingDate, input.ReadingDate, DbType.Date);
            parameters.Add(Params.DailyReading.BookName, input.BookName, DbType.String, size: DailyReadingLimits.BookNameMaxLength);
            parameters.Add(Params.DailyReading.BibleVerse, input.BibleVerse, DbType.String, size: DailyReadingLimits.BibleVerseMaxLength);
            parameters.Add(Params.DailyReading.Reference, input.Reference, DbType.String, size: DailyReadingLimits.ReferenceMaxLength);
            parameters.Add(Params.DailyReading.Content, input.Content, DbType.String, size: DailyReadingLimits.UnboundedTextSize);
        }

        #endregion Helpers
    }
}
