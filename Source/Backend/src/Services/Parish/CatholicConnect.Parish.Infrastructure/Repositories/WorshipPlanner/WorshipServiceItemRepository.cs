namespace CatholicConnect.Parish.Infrastructure.Repositories.WorshipPlanner
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IWorshipServiceItemRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_WorshipServiceItem_Manage through IDapperHandler for the parish of UserContextData (the service of an existing item is the item's, never
    ///   the request's); the songs travel as a table type; only Result DTOs leave this layer.
    /// </summary>
    public class WorshipServiceItemRepository(IDapperHandler dapperHandler, UserContextData userContext): IWorshipServiceItemRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the schedule items of a worship service of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Schedule grid of a service.
        /// Request Flow: IWorshipServiceItemService.GetItemsAsync() -> IWorshipServiceItemRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live items by order number with the team name and the song titles; a service of another parish has no rows (a few dozen, unpaged).
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceItemManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryAsync.
        /// Response Details: The items.
        /// </remarks>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>The items.</returns>
        public async Task<List<WorshipServiceItemListResult>> GetListAsync(int serviceId)
        {
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.WorshipPlanner.ServiceId, serviceId, DbType.Int32);
            var items = await dapperHandler.QueryAsync<WorshipServiceItemListResult>(StoredProcedure.WorshipServiceItemManage, parameters, CommandType.StoredProcedure);
            return [.. items];
        }

        /// <summary>
        /// Reads one schedule item with its song ids.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the schedule item form.
        /// Request Flow: IWorshipServiceItemService.GetItemAsync() -> IWorshipServiceItemRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An item of another parish, or of a deleted service, returns no result set.
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceItemManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The item, or null.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item, or null.</returns>
        public async Task<WorshipServiceItemResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var item = await dapperHandler.QueryMultipleAsync(StoredProcedure.WorshipServiceItemManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<WorshipServiceItemResult>();
                row?.SongIds = [.. await grid.ReadAsync<int>()];
                return row;
            }, CommandType.StoredProcedure);
            return item;
        }

        /// <summary>
        /// Reads the lists of the schedule item form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Team and Songs selects.
        /// Request Flow: IWorshipServiceItemService.GetOptionsAsync() -> IWorshipServiceItemRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Two result sets in one round trip: the live teams of the service and the live songs of the parish; a service of another parish returns
        /// no result set, so both lists are empty.
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceItemManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists.
        /// </remarks>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>The lists.</returns>
        public async Task<WorshipServiceItemOptionsResult> GetOptionsAsync(int serviceId)
        {
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.WorshipPlanner.ServiceId, serviceId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.WorshipServiceItemManage, parameters, async grid => grid.IsConsumed ? new WorshipServiceItemOptionsResult() : new WorshipServiceItemOptionsResult
            {
                Teams = [.. await grid.ReadAsync<LookupResult>()],
                Songs = [.. await grid.ReadAsync<LookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a schedule item with its songs to a worship service of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the schedule item form in add mode.
        /// Request Flow: IWorshipServiceItemService.AddItemAsync() -> IWorshipServiceItemRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the service, the team (of the service), the
        /// songs (of the parish) and the order number, and writes the item and its songs in one transaction.
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceItemManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the service.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> AddAsync(WorshipServiceItemDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.WorshipPlanner.ServiceId, input.ServiceId, DbType.Int32);
            using var songs = ToSongTable(input.SongIds);
            AddItemParameters(parameters, input, songs);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipServiceItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a schedule item and replaces its songs.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the schedule item form in edit mode.
        /// Request Flow: IWorshipServiceItemService.UpdateItemAsync() -> IWorshipServiceItemRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the service is the item's; the order number is checked without the
        /// row itself.
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceItemManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> UpdateAsync(WorshipServiceItemUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            using var songs = ToSongTable(input.SongIds);
            AddItemParameters(parameters, input, songs);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipServiceItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a schedule item.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Schedule grid.
        /// Request Flow: IWorshipServiceItemService.DeleteItemAsync() -> IWorshipServiceItemRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; refused while a live rehearsal uses the item.
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceItemManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipServiceItemManage, parameters, CommandType.StoredProcedure);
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
        /// Builds the table-valued parameter of the songs (Parish.WorshipItemSongType; each song once).
        /// </summary>
        /// <param name="songIds">The songs.</param>
        /// <returns>The table to pass as StoredProcedure.WorshipItemSongType.</returns>
        public static DataTable ToSongTable(IEnumerable<int> songIds)
        {
            ArgumentNullException.ThrowIfNull(songIds);
            var table = new DataTable();
            table.Columns.Add(nameof(WorshipServiceItemBaseDTO.SongIds), typeof(int));
            foreach (int songId in songIds.Distinct())
            {
                table.Rows.Add(songId);
            }

            return table;
        }

        /// <summary>
        /// Adds the columns an add and an update share, with the songs.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        /// <param name="songs">The songs as Parish.WorshipItemSongType rows.</param>
        public static void AddItemParameters(DynamicParameters parameters, WorshipServiceItemBaseDTO input, DataTable songs)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(songs);
            parameters.Add(Params.WorshipPlanner.Title, input.Title, DbType.String, size: WorshipPlannerLimits.TitleMaxLength);
            parameters.Add(Params.WorshipPlanner.Duration, input.Duration, DbType.String, size: WorshipPlannerLimits.DurationMaxLength);
            parameters.Add(Params.WorshipPlanner.OrderNo, input.OrderNo, DbType.Int16);
            parameters.Add(Params.WorshipPlanner.TeamId, input.TeamId, DbType.Int32);
            parameters.Add(Params.WorshipPlanner.LedBy, input.LedBy, DbType.String, size: WorshipPlannerLimits.LedByMaxLength);
            parameters.Add(Params.WorshipPlanner.StatusId, input.StatusId, DbType.Byte);
            parameters.Add(Params.WorshipPlanner.Songs, songs.AsTableValuedParameter(StoredProcedure.WorshipItemSongType));
        }

        #endregion Helpers
    }
}
