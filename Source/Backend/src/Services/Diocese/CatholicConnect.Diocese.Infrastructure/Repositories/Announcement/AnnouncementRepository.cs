namespace CatholicConnect.Diocese.Infrastructure.Repositories.Announcement
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAnnouncementRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Announcement_Manage through IDapperHandler, limited to UserContextData.DioceseId and decided for the user UserContextData.UserId; only Result DTOs leave this layer.
    /// </summary>
    public class AnnouncementRepository(IDapperHandler dapperHandler, UserContextData userContext): IAnnouncementRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the announcements the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the announcement list.
        /// Request Flow: IAnnouncementService.GetAnnouncementListAsync() -> IAnnouncementRepository.GetAnnouncementListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the optional date range as given; the visibility rule is the procedure's, from the user and the diocese of the token.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of AnnouncementSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the date range.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<AnnouncementSummaryResult>> GetAnnouncementListAsync(AnnouncementQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CallerId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.FromDate, query.FromDate, DbType.Date);
            parameters.Add(Params.Common.ToDate, query.ToDate, DbType.Date);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.AnnouncementManage, parameters, async grid => new PagedResult<AnnouncementSummaryResult>
            {
                Items = [.. await grid.ReadAsync<AnnouncementSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one announcement with its audience when the signed-in user may see it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the announcement edit form and the read-only dialog.
        /// Request Flow: IAnnouncementService.GetAnnouncementByIdAsync() -> IAnnouncementRepository.GetAnnouncementByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese and the user of the token, so an announcement of another diocese, or one outside the user's audience, is not found.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync (the row, then the audience).
        /// Response Details: The announcement, or null.
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>The announcement or null.</returns>
        public async Task<AnnouncementResult?> GetAnnouncementByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CallerId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var announcement = await dapperHandler.QueryMultipleAsync(StoredProcedure.AnnouncementManage, parameters, async grid =>
            {
                var row = await grid.ReadFirstOrDefaultAsync<AnnouncementResult>();
                var audiences = await grid.ReadAsync<AnnouncementAudienceResult>();
                row?.Audiences = [.. audiences];
                return row;
            }, CommandType.StoredProcedure);
            return announcement;
        }

        /// <summary>
        /// Reads the audiences the diocese can address.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Post To select of the form.
        /// Request Flow: IAnnouncementService.GetAnnouncementOptionsAsync() -> IAnnouncementRepository.GetAnnouncementOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token; the list is bounded (a few special audiences and the roles) and is returned whole.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Six (audience options) through IDapperHandler.QueryAsync.
        /// Response Details: The options, specials first, then the roles by name.
        /// </remarks>
        /// <returns>The audience options.</returns>
        public async Task<List<AnnouncementOptionResult>> GetAnnouncementOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CallerId, userContext.UserId, DbType.Int32);
            var options = await dapperHandler.QueryAsync<AnnouncementOptionResult>(StoredProcedure.AnnouncementManage, parameters, CommandType.StoredProcedure);
            return [.. options];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an announcement to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IAnnouncementService.AddAnnouncementAsync() -> IAnnouncementRepository.AddAnnouncementAsync() -> SQL Server.
        /// Validation Details: None; the validators checked the shape, the procedure checks the audience and the title.
        /// Business Logic: Passes the diocese of the token, the signed-in user as CreatedBy, and the audience as a JSON array.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id when positive, or -2 (audience), -99 (title exists).
        /// </remarks>
        /// <param name="input">The values of the new announcement.</param>
        /// <returns>The new id or a negative code.</returns>
        public async Task<int> AddAnnouncementAsync(AnnouncementDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = AnnouncementParameters.ForSave(input, (int)DefaultNumber.One, userContext);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AnnouncementManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an announcement of the diocese when the signed-in user is its author.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IAnnouncementService.UpdateAnnouncementAsync() -> IAnnouncementRepository.UpdateAnnouncementAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese and the user of the token (the author check is the procedure's); DioceseId and CreatedBy are never changed.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound, NotAuthor, AudienceInvalid or TitleExists.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        public async Task<AnnouncementSaveStatus> UpdateAnnouncementAsync(AnnouncementUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = AnnouncementParameters.ForSave(input, (int)DefaultNumber.Two, userContext);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AnnouncementManage, parameters, CommandType.StoredProcedure);
            return (AnnouncementSaveStatus)status;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an announcement of the diocese (soft delete) when the signed-in user is its author.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IAnnouncementService.DeleteAnnouncementAsync() -> IAnnouncementRepository.DeleteAnnouncementAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese and the user of the token (the author check is the procedure's).
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound or NotAuthor.
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<AnnouncementSaveStatus> DeleteAnnouncementAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CallerId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AnnouncementManage, parameters, CommandType.StoredProcedure);
            return (AnnouncementSaveStatus)status;
        }

        #endregion DELETE Methods
    }
}
