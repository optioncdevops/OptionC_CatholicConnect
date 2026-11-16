namespace CatholicConnect.Parish.Infrastructure.Repositories.Announcement
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAnnouncementRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Announcement_Manage through IDapperHandler with the parish, the user and the role of UserContextData on every action (the procedure
    ///   decides what the caller may see and change); the audience travels as dbo.AnnouncementAudienceType, empty for the actions that do not use it; only
    ///   Result DTOs leave this layer.
    /// </summary>
    public class AnnouncementRepository(IDapperHandler dapperHandler, UserContextData userContext): IAnnouncementRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the announcements the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Announcements grid.
        /// Request Flow: IAnnouncementService.GetAnnouncementsAsync() -> IAnnouncementRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The parish's own announcements the caller may see and the diocese's addressed to the parish level; the current ones without a range,
        /// else those inside it; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of AnnouncementListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional range.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<AnnouncementListResult>> GetListAsync(AnnouncementQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            using var audiences = ToAudienceTable([]);
            var parameters = Scope(DefaultNumber.Five, audiences);
            parameters.Add(Params.Announcement.FromDate, query.FromDate, DbType.Date);
            parameters.Add(Params.Announcement.ToDate, query.ToDate, DbType.Date);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.AnnouncementManage, parameters, async grid => new PagedResult<AnnouncementListResult>
            {
                Items = [.. await grid.ReadAsync<AnnouncementListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one announcement the caller may see with its audience.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view of an announcement.
        /// Request Flow: IAnnouncementService.GetAnnouncementAsync() -> IAnnouncementRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An announcement the caller may not see (another parish's, or not addressed to the caller) has no row.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The announcement with its audience, or null.
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>The announcement, or null.</returns>
        public async Task<AnnouncementResult?> GetByIdAsync(int id)
        {
            using var audiences = ToAudienceTable([]);
            var parameters = Scope(DefaultNumber.Four, audiences);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var announcement = await dapperHandler.QueryMultipleAsync(StoredProcedure.AnnouncementManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<AnnouncementResult>();
                row?.Audiences = [.. await grid.ReadAsync<LookupResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return announcement;
        }

        /// <summary>
        /// Reads the audiences a parish announcement may address.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Post To select of the form.
        /// Request Flow: IAnnouncementService.GetOptionsAsync() -> IAnnouncementRepository.GetAudiencesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: All, Family Head, Ministries Head and the roles of the parish other than the Admin and the pastors (a handful, unpaged).
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryAsync.
        /// Response Details: The audiences.
        /// </remarks>
        /// <returns>The audiences.</returns>
        public async Task<List<LookupResult>> GetAudiencesAsync()
        {
            using var audiences = ToAudienceTable([]);
            var options = await dapperHandler.QueryAsync<LookupResult>(StoredProcedure.AnnouncementManage, Scope(DefaultNumber.Six, audiences), CommandType.StoredProcedure);
            return [.. options];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an announcement to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IAnnouncementService.AddAnnouncementAsync() -> IAnnouncementRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId as the author (CreatedBy); the procedure checks the audience and the title in the parish
        /// and writes the announcement and its audience in one transaction.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or an AnnouncementSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<AnnouncementSaveResult> AddAsync(AnnouncementDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var audiences = ToAudienceTable(input.AudienceIds);
            var parameters = Scope(DefaultNumber.One, audiences);
            AddAnnouncementParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<AnnouncementSaveResult>(StoredProcedure.AnnouncementManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an announcement of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IAnnouncementService.UpdateAnnouncementAsync() -> IAnnouncementRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (the procedure stamps UpdatedBy with it and refuses a caller who is neither the author nor the Pastor, P66); the
        /// audience is replaced in the same transaction.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: an AnnouncementSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<AnnouncementSaveResult> UpdateAsync(AnnouncementUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var audiences = ToAudienceTable(input.AudienceIds);
            var parameters = Scope(DefaultNumber.Two, audiences);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddAnnouncementParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<AnnouncementSaveResult>(StoredProcedure.AnnouncementManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an announcement of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IAnnouncementService.DeleteAnnouncementAsync() -> IAnnouncementRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (the procedure stamps UpdatedBy with it and refuses a caller who is neither the author nor the Pastor, P66).
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: an AnnouncementSaveStatus.
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<AnnouncementSaveResult> DeleteAsync(int id)
        {
            using var audiences = ToAudienceTable([]);
            var parameters = Scope(DefaultNumber.Three, audiences);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<AnnouncementSaveResult>(StoredProcedure.AnnouncementManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish, the user and the role of the token, and the audience.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="audiences">The audience as dbo.AnnouncementAudienceType rows (empty for the actions that do not use it).</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, DataTable audiences)
        {
            ArgumentNullException.ThrowIfNull(audiences);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Announcement.Audiences, audiences.AsTableValuedParameter(StoredProcedure.AnnouncementAudienceType));
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the audience (dbo.AnnouncementAudienceType; each audience once).
        /// </summary>
        /// <param name="audienceIds">The audiences.</param>
        /// <returns>The table to pass as StoredProcedure.AnnouncementAudienceType.</returns>
        public static DataTable ToAudienceTable(IEnumerable<int> audienceIds)
        {
            ArgumentNullException.ThrowIfNull(audienceIds);
            var table = new DataTable();
            table.Columns.Add(nameof(AnnouncementBaseDTO.AudienceIds), typeof(int));
            foreach (int audienceId in audienceIds.Distinct())
            {
                table.Rows.Add(audienceId);
            }

            return table;
        }

        /// <summary>
        /// Adds the columns an add and an update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddAnnouncementParameters(DynamicParameters parameters, AnnouncementBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Announcement.Title, input.Title, DbType.String, size: AnnouncementLimits.TitleMaxLength);
            parameters.Add(Params.Announcement.Content, input.Content, DbType.String, size: AnnouncementLimits.UnboundedTextSize);
            parameters.Add(Params.Announcement.DateFrom, input.DateFrom, DbType.Date);
            parameters.Add(Params.Announcement.DateTo, input.DateTo, DbType.Date);
        }

        #endregion Helpers
    }
}
