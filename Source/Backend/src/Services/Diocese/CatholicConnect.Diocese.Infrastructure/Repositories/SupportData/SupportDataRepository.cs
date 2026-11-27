namespace CatholicConnect.Diocese.Infrastructure.Repositories.SupportData
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISupportDataRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_SupportData_Manage through IDapperHandler; the diocese and the creator and updater columns come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class SupportDataRepository(IDapperHandler dapperHandler, UserContextData userContext): ISupportDataRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of one Data Acquisition list with the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the list of the page for the selected node.
        /// Request Flow: ISupportDataService.GetSupportDataListAsync() -> SupportDataRepository.GetSupportDataListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The diocese is UserContextData.DioceseId; the paging, search and sort are applied in SQL.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync (page, then total count).
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The list and the paging, search and sort values.</param>
        /// <returns>The page of rows.</returns>
        public async Task<PagedResult<SupportDataResult>> GetSupportDataListAsync(SupportDataQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.SupportData.SupportDataId, query.SupportDataId, DbType.Int32);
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
        /// Reads one row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a role.
        /// Request Flow: ISupportDataService.GetSupportDataByIdAsync() -> SupportDataRepository.GetSupportDataByIdAsync() -> SQL Server.
        /// Validation Details: None; the key DTO was validated before the action ran.
        /// Business Logic: A role of another diocese, a deleted role and an unknown id all read as no row; the row has its own result type so the list call and this call never share a Dapper command setup.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The row, or null.
        /// </remarks>
        /// <param name="key">The list and the row.</param>
        /// <returns>The row, or null when it is not found.</returns>
        public async Task<SupportDataEditResult?> GetSupportDataByIdAsync(SupportDataKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.SupportData.SupportDataId, key.SupportDataId, DbType.Int32);
            parameters.Add(Params.Common.Id, key.Id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<SupportDataEditResult>(StoredProcedure.SupportDataManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add button of the User Role list.
        /// Request Flow: ISupportDataService.AddSupportDataAsync() -> SupportDataRepository.AddSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as CreatedBy; the procedure checks the name under a lock.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or a SupportDataSaveStatus.
        /// </remarks>
        /// <param name="input">The list and the name.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<SupportDataSaveResult> AddSupportDataAsync(SupportDataDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.SupportData.SupportDataId, input.SupportDataId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: SupportDataLimits.NewsCategoryNameMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SupportDataSaveResult>(StoredProcedure.SupportDataManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit action of the User Role list.
        /// Request Flow: ISupportDataService.UpdateSupportDataAsync() -> SupportDataRepository.UpdateSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; the procedure refuses a global role and a role of another diocese.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SupportDataSaveStatus.
        /// </remarks>
        /// <param name="input">The list, the row and the name.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<SupportDataSaveResult> UpdateSupportDataAsync(SupportDataUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.SupportData.SupportDataId, input.SupportDataId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: SupportDataLimits.NewsCategoryNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SupportDataSaveResult>(StoredProcedure.SupportDataManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a role of the signed-in user's diocese (soft delete) with the diocese's rights of the role.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the User Role list.
        /// Request Flow: ISupportDataService.DeleteSupportDataAsync() -> SupportDataRepository.DeleteSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the key DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; the procedure refuses a global role, a role in use and a role of another diocese.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SupportDataSaveStatus.
        /// </remarks>
        /// <param name="key">The list and the row.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<SupportDataSaveResult> DeleteSupportDataAsync(SupportDataKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.SupportData.SupportDataId, key.SupportDataId, DbType.Int32);
            parameters.Add(Params.Common.Id, key.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SupportDataSaveResult>(StoredProcedure.SupportDataManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
