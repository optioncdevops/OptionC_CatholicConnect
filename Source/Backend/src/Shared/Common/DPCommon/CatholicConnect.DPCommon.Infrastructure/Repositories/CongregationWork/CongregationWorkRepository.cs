namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationWork
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationWorkRepository for the DPCommon library (the works of a congregation present in a diocese, phase RC5).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationWork_Manage through IDapperHandler with the diocese of UserContextData and the type of the calling menu, never values of the request;
    ///   only Result DTOs leave this layer.
    /// </summary>
    public class CongregationWorkRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationWorkRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the works of a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Works tab of the Congregation Details page.
        /// Request Flow: ICongregationWorkService.GetListAsync() -> ICongregationWorkRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A presence of another diocese or type gives an empty page; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationWorkManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationWorkListResult.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort, active and work type filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationWorkListResult>> GetListAsync(CongregationType type, CongregationWorkQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, type);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.CongregationWork.WorkTypeId, query.WorkTypeId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationWorkManage, parameters, async grid => new PagedResult<CongregationWorkListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationWorkListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one work.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Work dialog.
        /// Request Flow: ICongregationWorkService.GetByIdAsync() -> ICongregationWorkRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A work of another diocese or type gives no row.
        /// Repository Interaction: Runs StoredProcedure.CongregationWorkManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The work, or null.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The work identifier.</param>
        /// <returns>The work, or null.</returns>
        public async Task<CongregationWorkDetailResult?> GetByIdAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Four, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<CongregationWorkDetailResult>(StoredProcedure.CongregationWorkManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the active work types and the active works of every congregation in the diocese matching the search.
        /// </summary>
        /// <remarks>
        /// Purpose: The Work Type select of the work form and the Type filter of the Works tab; the works of the diocese for a work select.
        /// Request Flow: ICongregationWorkService.GetOptionsAsync() -> ICongregationWorkRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The works are those of every live presence of the diocese (both types, RC7), at most CongregationLimits.WorkOptionsMaxRows by name.
        /// Repository Interaction: Runs StoredProcedure.CongregationWorkManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The work types, then the works.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The prefix of the work name.</param>
        /// <returns>The two lists.</returns>
        public async Task<CongregationWorkOptionsResult> GetOptionsAsync(CongregationType type, CongregationWorkOptionsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Six, type);
            parameters.Add(Params.Common.PageSize, CongregationLimits.WorkOptionsMaxRows, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationWorkManage, parameters, async grid => new CongregationWorkOptionsResult
            {
                WorkTypes = [.. await grid.ReadAsync<CongregationLookupOptionResult>()],
                Works = [.. await grid.ReadAsync<CongregationAssignmentTargetResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a work to a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Work dialog.
        /// Request Flow: ICongregationWorkService.AddAsync() -> ICongregationWorkRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a presence of another diocese or type (0), a parish or parish institution outside the diocese (-5), an inactive work type
        /// (-6), dates out of order (-7) and a name already used in the presence (-99); the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationWorkManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence and the work fields.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        public async Task<int> AddAsync(CongregationType type, CongregationWorkDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.One, type, input);
            parameters.Add(Params.Common.PresenceId, input.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationWorkManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a work.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Work dialog.
        /// Request Flow: ICongregationWorkService.UpdateAsync() -> ICongregationWorkRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The same refusals as the insert; the presence of the work never changes; the editor is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationWorkManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 updated, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The work and its fields.</param>
        /// <returns>1 updated, or a refusal code.</returns>
        public async Task<int> UpdateAsync(CongregationType type, CongregationWorkUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.Two, type, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationWorkManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a work.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Works tab.
        /// Request Flow: ICongregationWorkService.DeleteAsync() -> ICongregationWorkRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A work of another diocese or type is not found (0); a work with current assignments is refused (-4).
        /// Repository Interaction: Runs StoredProcedure.CongregationWorkManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 deleted, 0 not found, -4 in use.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The work identifier.</param>
        /// <returns>1 deleted, 0 not found, -4 in use.</returns>
        public async Task<int> DeleteAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Three, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationWorkManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese of the signed-in user and the type of the menu.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, CongregationType type)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CongregationType, (byte)type, DbType.Byte);
            return parameters;
        }

        /// <summary>
        /// Starts the parameter set of an insert or update with the scope and every work field.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The work fields.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Fields(DefaultNumber action, CongregationType type, CongregationWorkFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action, type);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CongregationLimits.WorkNameMaxLength);
            parameters.Add(Params.CongregationWork.WorkTypeId, input.WorkTypeId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.Common.ParishInstitutionId, input.ParishInstitutionId, DbType.Int32);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EndedOn, input.EndedOn, DbType.Date);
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
