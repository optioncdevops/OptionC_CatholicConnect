namespace CatholicConnect.Parish.Infrastructure.Repositories.Song
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISongRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Song_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class SongRepository(IDapperHandler dapperHandler, UserContextData userContext): ISongRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the songs of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Song Library grid.
        /// Request Flow: ISongService.GetSongsAsync() -> ISongRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the category, the paging, search and sort as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SongManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SongListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the category.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SongListResult>> GetListAsync(SongQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Song.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SongManage, parameters, async grid => new PagedResult<SongListResult>
            {
                Items = [.. await grid.ReadAsync<SongListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one song of the signed-in user's parish with its category name.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: ISongService.GetSongAsync() -> ISongRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A song of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.SongManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The song, or null.
        /// </remarks>
        /// <param name="id">The song identifier.</param>
        /// <returns>The song, or null.</returns>
        public async Task<SongResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var song = await dapperHandler.QueryFirstOrDefaultAsync<SongResult>(StoredProcedure.SongManage, parameters, CommandType.StoredProcedure);
            return song;
        }

        /// <summary>
        /// Reads the song categories of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Category select of the form and the filter of the grid.
        /// Request Flow: ISongService.GetOptionsAsync() -> ISongRepository.GetCategoriesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The categories of the parish (the Data Acquisition list), by name.
        /// Repository Interaction: Runs StoredProcedure.SongManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryAsync.
        /// Response Details: The categories.
        /// </remarks>
        /// <returns>The categories.</returns>
        public async Task<List<LookupResult>> GetCategoriesAsync()
        {
            var categories = await dapperHandler.QueryAsync<LookupResult>(StoredProcedure.SongManage, Scope(DefaultNumber.Six), CommandType.StoredProcedure);
            return [.. categories];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a song to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ISongService.AddSongAsync() -> ISongRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the category and the title in the parish.
        /// Repository Interaction: Runs StoredProcedure.SongManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a WorshipContentSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipContentSaveResult> AddAsync(SongDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            AddSongParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipContentSaveResult>(StoredProcedure.SongManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Adds a song category to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The inline "add category" of the song form (legacy dialog).
        /// Request Flow: ISongService.AddCategoryAsync() -> ISongRepository.AddCategoryAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the name in the parish.
        /// Repository Interaction: Runs StoredProcedure.SongManage with ActionId DefaultNumber.Seven (add category) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new category identifier, or WorshipContentSaveStatus.Exists.
        /// </remarks>
        /// <param name="input">The category name.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipContentSaveResult> AddCategoryAsync(SongCategoryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: SongLimits.CategoryNameMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipContentSaveResult>(StoredProcedure.SongManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a song of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ISongService.UpdateSongAsync() -> ISongRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.SongManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipContentSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipContentSaveResult> UpdateAsync(SongUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddSongParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipContentSaveResult>(StoredProcedure.SongManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a song of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: ISongService.DeleteSongAsync() -> ISongRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.SongManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipContentSaveStatus.
        /// </remarks>
        /// <param name="id">The song identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipContentSaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipContentSaveResult>(StoredProcedure.SongManage, parameters, CommandType.StoredProcedure);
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
        public static void AddSongParameters(DynamicParameters parameters, SongDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Song.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Song.Title, input.Title, DbType.String, size: SongLimits.TitleMaxLength);
            parameters.Add(Params.Song.Link, input.Link, DbType.String, size: SongLimits.LinkMaxLength);
            parameters.Add(Params.Song.Lyrics, input.Lyrics, DbType.String, size: SongLimits.UnboundedTextSize);
        }

        #endregion Helpers
    }
}
