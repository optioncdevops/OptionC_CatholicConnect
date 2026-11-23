namespace CatholicConnect.Diocese.Infrastructure.Repositories.CongregationPortal
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPortalWorkRepository for the Diocese microservice (Congregation portal, RC7).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationPortalWork_Manage through IDapperHandler with the scope of the token (UserContextData); the procedure runs the Diocese work procedure with the
    ///   presence's diocese and type; only Result DTOs leave this layer.
    /// </summary>
    public class PortalWorkRepository(IDapperHandler dapperHandler, UserContextData userContext): IPortalWorkRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the works in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Works page of the portal (a Provincial).
        /// Request Flow: PortalWorkService.GetWorkListAsync() -> PortalWorkRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; PortalWorkQueryDTOValidator ran before the action.
        /// Business Logic: Page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalWorkManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PortalWorkListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PortalWorkListResult>> GetListAsync(PortalWorkQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.PortalWork.WorkTypeId, query.WorkTypeId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationPortalWorkManage, parameters, async grid => new PagedResult<PortalWorkListResult>
            {
                Items = [.. await grid.ReadAsync<PortalWorkListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one work in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the work form.
        /// Request Flow: PortalWorkService.GetWorkByIdAsync() -> PortalWorkRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A work outside the scope is not found.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalWorkManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The Diocese work detail, or null.
        /// </remarks>
        /// <param name="id">The work identifier.</param>
        /// <returns>The work, or null when it is not in scope.</returns>
        public async Task<CongregationWorkDetailResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<CongregationWorkDetailResult>(StoredProcedure.CongregationPortalWorkManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the work types and the parishes of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the work form.
        /// Request Flow: PortalWorkService.GetWorkOptionsAsync() -> PortalWorkRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None; PortalWorkOptionQueryDTOValidator ran before the action.
        /// Business Logic: Two result sets; no parish without a presence in scope.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalWorkManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PortalWorkOptionsResult.
        /// </remarks>
        /// <param name="query">The optional presence and the parish name prefix.</param>
        /// <returns>The options.</returns>
        public async Task<PortalWorkOptionsResult> GetOptionsAsync(PortalWorkOptionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationPortalWorkManage, parameters, async grid => new PortalWorkOptionsResult
            {
                WorkTypes = [.. await grid.ReadAsync<CongregationLookupOptionResult>()],
                Parishes = [.. await grid.ReadAsync<CongregationParishOptionResult>()]
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a work to a presence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Work form.
        /// Request Flow: PortalWorkService.AddWorkAsync() -> PortalWorkRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; CongregationWorkDTOValidator ran before the action.
        /// Business Logic: The Diocese work rules; a presence outside the scope answers 0.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalWorkManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier or a CongregationWorkOutcome.
        /// </remarks>
        /// <param name="input">The presence and the work fields.</param>
        /// <returns>The new identifier, or a CongregationWorkOutcome.</returns>
        public async Task<int> AddAsync(CongregationWorkDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.One, input);
            parameters.Add(Params.Common.PresenceId, input.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPortalWorkManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a work in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Work form.
        /// Request Flow: PortalWorkService.UpdateWorkAsync() -> PortalWorkRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; CongregationWorkUpdateDTOValidator ran before the action.
        /// Business Logic: The Diocese work rules; a work outside the scope answers 0.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalWorkManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationWorkOutcome.
        /// </remarks>
        /// <param name="input">The work and its new fields.</param>
        /// <returns>A CongregationWorkOutcome.</returns>
        public async Task<int> UpdateAsync(CongregationWorkUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.Two, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPortalWorkManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a work in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Works page.
        /// Request Flow: PortalWorkService.DeleteWorkAsync() -> PortalWorkRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Refused with current assignments (-4); a work outside the scope answers 0.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalWorkManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationWorkOutcome.
        /// </remarks>
        /// <param name="id">The work identifier.</param>
        /// <returns>A CongregationWorkOutcome.</returns>
        public async Task<int> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPortalWorkManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Builds the parameters every call of the procedure takes: the action and the token's scope.
        /// </summary>
        /// <param name="action">The action (ActionId) of the procedure.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.HouseId, userContext.HouseId > 0 ? userContext.HouseId : null, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Builds the parameters of an insert or update: the scope and the work fields.
        /// </summary>
        /// <param name="action">The action (ActionId) of the procedure.</param>
        /// <param name="input">The work fields.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters Fields(DefaultNumber action, CongregationWorkFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CongregationLimits.WorkNameMaxLength);
            parameters.Add(Params.PortalWork.WorkTypeId, input.WorkTypeId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.Common.ParishInstitutionId, input.ParishInstitutionId, DbType.Int32);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.PortalWork.EndedOn, input.EndedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: CongregationLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: CongregationLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: CongregationLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: CongregationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: CongregationLimits.WebsiteMaxLength);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.NotesMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            return parameters;
        }

        #endregion Helpers
    }
}
