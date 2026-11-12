namespace CatholicConnect.Parish.Infrastructure.Repositories.SupportData
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISupportDataRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_SupportData_Manage through IDapperHandler; the parish and the creator and updater columns come from UserContextData; only Result
    ///   DTOs leave this layer.
    /// </summary>
    public class SupportDataRepository(IDapperHandler dapperHandler, UserContextData userContext): ISupportDataRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of a Data Acquisition list of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the selected node.
        /// Request Flow: ISupportDataService.GetSupportDataListAsync() -> ISupportDataRepository.GetSupportDataListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the node, paging, search, sort and study level filter as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SupportDataResult.
        /// </remarks>
        /// <param name="query">The node, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SupportDataResult>> GetSupportDataListAsync(SupportDataQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.SupportData.SupportDataId, query.SupportDataId, DbType.Int32);
            parameters.Add(Params.Common.StudyLevelId, query.StudyLevelId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SupportDataManage, parameters, async grid => new PagedResult<SupportDataResult>
            {
                Items = [.. await grid.ReadAsync<SupportDataResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one row of a node of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit modal.
        /// Request Flow: ISupportDataService.GetSupportDataByIdAsync() -> ISupportDataRepository.GetSupportDataByIdAsync() -> SQL Server.
        /// Validation Details: None; the key DTO was validated before the action ran.
        /// Business Logic: A row of another parish, or a deleted role, is not found.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The row (SupportDataEditResult), or null.
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>The row or null.</returns>
        public async Task<SupportDataEditResult?> GetSupportDataByIdAsync(SupportDataKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.SupportData.SupportDataId, key.SupportDataId, DbType.Int32);
            parameters.Add(Params.Common.Id, key.Id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<SupportDataEditResult>(StoredProcedure.SupportDataManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the study levels of the signed-in user's parish for the Program modal.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Study Level select of the Program modal and the study level filter of the Program list.
        /// Request Flow: ISupportDataService.GetStudyLevelOptionListAsync() -> ISupportDataRepository.GetStudyLevelOptionListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The study levels of the parish by name; a bounded list returned whole.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Six (study level options) through IDapperHandler.QueryAsync.
        /// Response Details: The study levels.
        /// </remarks>
        /// <returns>The study levels.</returns>
        public async Task<List<SupportDataBaseResult>> GetStudyLevelOptionListAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var levels = await dapperHandler.QueryAsync<SupportDataBaseResult>(StoredProcedure.SupportDataManage, parameters, CommandType.StoredProcedure);
            return [.. levels];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a row to a node of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add modal.
        /// Request Flow: ISupportDataService.AddSupportDataAsync() -> ISupportDataRepository.AddSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the duplicate name and the study level in one transaction.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a negative SupportDataSaveStatus.
        /// </remarks>
        /// <param name="input">The node, the name and, for a program, the study level.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<SupportDataSaveResult> AddSupportDataAsync(SupportDataDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.SupportData.SupportDataId, input.SupportDataId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: SupportDataLimits.NameMaxLength);
            parameters.Add(Params.Common.StudyLevelId, input.StudyLevelId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SupportDataSaveResult>(StoredProcedure.SupportDataManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a row of a node of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit modal.
        /// Request Flow: ISupportDataService.UpdateSupportDataAsync() -> ISupportDataRepository.UpdateSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure refuses a global role, a row of another parish and a duplicate name.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SupportDataSaveStatus.
        /// </remarks>
        /// <param name="input">The node, the identifier, the new name and, for a program, the study level.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<SupportDataSaveResult> UpdateSupportDataAsync(SupportDataUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.SupportData.SupportDataId, input.SupportDataId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: SupportDataLimits.NameMaxLength);
            parameters.Add(Params.Common.StudyLevelId, input.StudyLevelId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SupportDataSaveResult>(StoredProcedure.SupportDataManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a row of a node of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: ISupportDataService.DeleteSupportDataAsync() -> ISupportDataRepository.DeleteSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure refuses a global role, a row of another parish and a row in use.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SupportDataSaveStatus.
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<SupportDataSaveResult> DeleteSupportDataAsync(SupportDataKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.SupportData.SupportDataId, key.SupportDataId, DbType.Int32);
            parameters.Add(Params.Common.Id, key.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SupportDataSaveResult>(StoredProcedure.SupportDataManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
