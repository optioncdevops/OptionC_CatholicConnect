namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationPresence
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationPresenceRepository for the DPCommon library (the congregations present in a diocese).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationPresence_Manage through IDapperHandler with the diocese of UserContextData and the type of the calling menu, never values of the
    ///   request; only Result DTOs leave this layer.
    /// </summary>
    public class CongregationPresenceRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationPresenceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the congregations of the type present in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Congregations tab of a Religious Men or Women Congregations page.
        /// Request Flow: ICongregationPresenceService.GetListAsync() -> ICongregationPresenceRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the scope, the type, the status filter and the paging, search and sort as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationPresenceManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationPresenceListResult.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationPresenceListResult>> GetListAsync(CongregationType type, CongregationPresenceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, type);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationPresenceManage, parameters, async grid => new PagedResult<CongregationPresenceListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationPresenceListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one congregation of the type present in the diocese with the master card and the tab counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Congregation Details page and the edit form.
        /// Request Flow: ICongregationPresenceService.GetByIdAsync() -> ICongregationPresenceRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A presence of another diocese or type gives no row (RC3).
        /// Repository Interaction: Runs StoredProcedure.CongregationPresenceManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The presence, or null.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The presence, or null.</returns>
        public async Task<CongregationPresenceDetailResult?> GetByIdAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Four, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<CongregationPresenceDetailResult>(StoredProcedure.CongregationPresenceManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the active congregations of the type present in the diocese for a select.
        /// </summary>
        /// <remarks>
        /// Purpose: The congregation selects of the later tabs (works, assignments).
        /// Request Flow: ICongregationPresenceService.GetOptionsAsync() -> ICongregationPresenceRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Active presences of the diocese and type only.
        /// Repository Interaction: Runs StoredProcedure.CongregationPresenceManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryAsync.
        /// Response Details: The presences ordered by congregation name.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The presences.</returns>
        public async Task<IReadOnlyList<CongregationPresenceOptionResult>> GetOptionsAsync(CongregationType type)
        {
            var parameters = Scope(DefaultNumber.Six, type);
            return [.. await dapperHandler.QueryAsync<CongregationPresenceOptionResult>(StoredProcedure.CongregationPresenceManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads the active congregations of the type not yet present in the diocese whose name or abbreviation starts with the search text.
        /// </summary>
        /// <remarks>
        /// Purpose: The searchable Congregation select of the Add Congregation dialog (never the whole master in the browser).
        /// Request Flow: ICongregationPresenceService.GetMasterOptionsAsync() -> ICongregationPresenceRepository.GetMasterOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: At most CongregationLimits.MasterOptionsMaxRows rows (passed as the page size, the TOP of the procedure).
        /// Repository Interaction: Runs StoredProcedure.CongregationPresenceManage with ActionId DefaultNumber.Seven (master options) through IDapperHandler.QueryAsync.
        /// Response Details: The congregations ordered by name.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The search text.</param>
        /// <returns>The congregations.</returns>
        public async Task<IReadOnlyList<CongregationMasterOptionResult>> GetMasterOptionsAsync(CongregationType type, CongregationMasterQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Seven, type);
            parameters.Add(Params.Common.PageSize, CongregationLimits.MasterOptionsMaxRows, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            return [.. await dapperHandler.QueryAsync<CongregationMasterOptionResult>(StoredProcedure.CongregationPresenceManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads the active provinces of a congregation of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Province select of the Add Congregation dialog once a congregation is chosen.
        /// Request Flow: ICongregationPresenceService.GetProvinceOptionsAsync() -> ICongregationPresenceRepository.GetProvinceOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A congregation of the other type gives no province.
        /// Repository Interaction: Runs StoredProcedure.CongregationPresenceManage with ActionId DefaultNumber.Eight (province options) through IDapperHandler.QueryAsync.
        /// Response Details: The provinces ordered by name.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="congregationId">The congregation of the master.</param>
        /// <returns>The provinces.</returns>
        public async Task<IReadOnlyList<CongregationProvinceOptionResult>> GetProvinceOptionsAsync(CongregationType type, int congregationId)
        {
            var parameters = Scope(DefaultNumber.Eight, type);
            parameters.Add(Params.CongregationPresence.CongregationId, congregationId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<CongregationProvinceOptionResult>(StoredProcedure.CongregationPresenceManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a congregation of the type to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Congregation dialog.
        /// Request Flow: ICongregationPresenceService.AddAsync() -> ICongregationPresenceRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a master that is not live, active or of the type (-5), one already present (-99) and a province of another
        /// congregation (-6); the new presence is Active and the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationPresenceManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The congregation, province and arrival date.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        public async Task<int> AddAsync(CongregationType type, CongregationPresenceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One, type);
            parameters.Add(Params.CongregationPresence.CongregationId, input.CongregationId, DbType.Int32);
            parameters.Add(Params.CongregationPresence.ProvinceId, input.ProvinceId, DbType.Int32);
            parameters.Add(Params.CongregationPresence.ArrivedOn, input.ArrivedOn, DbType.Date);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPresenceManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a congregation of the type present in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: ICongregationPresenceService.UpdateAsync() -> ICongregationPresenceRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a presence of another diocese or type (0), a province of another congregation (-6) and a withdrawn status without a date
        /// (-7); the withdrawal date is kept only for the Withdrawn status; the editor is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationPresenceManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 updated, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence fields.</param>
        /// <returns>1 updated, or a refusal code.</returns>
        public async Task<int> UpdateAsync(CongregationType type, CongregationPresenceUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two, type);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.CongregationPresence.ProvinceId, input.ProvinceId, DbType.Int32);
            parameters.Add(Params.CongregationPresence.ArrivedOn, input.ArrivedOn, DbType.Date);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.CongregationPresence.WithdrawnOn, input.WithdrawnOn, DbType.Date);
            parameters.Add(Params.CongregationPresence.AgreementSignedOn, input.AgreementSignedOn, DbType.Date);
            parameters.Add(Params.Common.AgreementValidTo, input.AgreementValidTo, DbType.Date);
            parameters.Add(Params.CongregationPresence.ContactName, input.ContactName, DbType.String, size: CongregationLimits.ContactNameMaxLength);
            parameters.Add(Params.Common.ContactEmail, input.ContactEmail, DbType.String, size: CongregationLimits.EmailMaxLength);
            parameters.Add(Params.Common.ContactPhone, input.ContactPhone, DbType.String, size: CongregationLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.PresenceNotesMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPresenceManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a congregation of the type from the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Congregations tab.
        /// Request Flow: ICongregationPresenceService.DeleteAsync() -> ICongregationPresenceRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A presence of another diocese or type is not found (0).
        /// Repository Interaction: Runs StoredProcedure.CongregationPresenceManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 deleted, 0 not found.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The presence identifier.</param>
        /// <returns>1 deleted, 0 not found.</returns>
        public async Task<int> DeleteAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Three, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPresenceManage, parameters, CommandType.StoredProcedure);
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

        #endregion Helpers
    }
}
