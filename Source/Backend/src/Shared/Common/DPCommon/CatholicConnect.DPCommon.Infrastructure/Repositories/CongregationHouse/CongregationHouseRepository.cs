namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationHouse
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationHouseRepository for the DPCommon library (the houses of a congregation present in a diocese).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationHouse_Manage through IDapperHandler with the diocese of UserContextData and the type of the calling menu, never values of the request;
    ///   only Result DTOs leave this layer.
    /// </summary>
    public class CongregationHouseRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationHouseRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the houses of a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Houses tab of the Congregation Details page.
        /// Request Flow: ICongregationHouseService.GetListAsync() -> ICongregationHouseRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A presence of another diocese or type gives an empty page; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationHouseManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationHouseListResult.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and active filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationHouseListResult>> GetListAsync(CongregationType type, CongregationHouseQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, type);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.CongregationHouse.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationHouseManage, parameters, async grid => new PagedResult<CongregationHouseListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationHouseListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one house.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit House dialog.
        /// Request Flow: ICongregationHouseService.GetByIdAsync() -> ICongregationHouseRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A house of another diocese or type gives no row.
        /// Repository Interaction: Runs StoredProcedure.CongregationHouseManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The house, or null.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The house identifier.</param>
        /// <returns>The house, or null.</returns>
        public async Task<CongregationHouseDetailResult?> GetByIdAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Four, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<CongregationHouseDetailResult>(StoredProcedure.CongregationHouseManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the active house types and the active houses of a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: The House Type select of the house form and the House select of the document form.
        /// Request Flow: ICongregationHouseService.GetOptionsAsync() -> ICongregationHouseRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The houses of a presence of another diocese or type are not returned.
        /// Repository Interaction: Runs StoredProcedure.CongregationHouseManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The house types, then the houses.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="presenceId">The presence.</param>
        /// <returns>The two lists.</returns>
        public async Task<CongregationHouseOptionsResult> GetOptionsAsync(CongregationType type, int presenceId)
        {
            var parameters = Scope(DefaultNumber.Six, type);
            parameters.Add(Params.Common.PresenceId, presenceId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationHouseManage, parameters, async grid => new CongregationHouseOptionsResult
            {
                HouseTypes = [.. await grid.ReadAsync<CongregationLookupOptionResult>()],
                Houses = [.. await grid.ReadAsync<CongregationLookupOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a house to a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add House dialog.
        /// Request Flow: ICongregationHouseService.AddAsync() -> ICongregationHouseRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a presence of another diocese or type (0), a parish outside the diocese (-5), an inactive house type (-6), dates out of
        /// order (-7) and a name already used in the presence (-99); the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationHouseManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence and the house fields.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        public async Task<int> AddAsync(CongregationType type, CongregationHouseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.One, type, input);
            parameters.Add(Params.Common.PresenceId, input.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationHouseManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a house.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit House dialog.
        /// Request Flow: ICongregationHouseService.UpdateAsync() -> ICongregationHouseRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The same refusals as the insert; the presence of the house never changes; the editor is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationHouseManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 updated, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The house and its fields.</param>
        /// <returns>1 updated, or a refusal code.</returns>
        public async Task<int> UpdateAsync(CongregationType type, CongregationHouseUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.Two, type, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationHouseManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a house.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Houses tab.
        /// Request Flow: ICongregationHouseService.DeleteAsync() -> ICongregationHouseRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A house of another diocese or type is not found (0). The refusal for current residents comes with the assignments (phase RC4).
        /// Repository Interaction: Runs StoredProcedure.CongregationHouseManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 deleted, 0 not found.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The house identifier.</param>
        /// <returns>1 deleted, 0 not found.</returns>
        public async Task<int> DeleteAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Three, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationHouseManage, parameters, CommandType.StoredProcedure);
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
        /// Starts the parameter set of an insert or update with the scope and every house field.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The house fields.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Fields(DefaultNumber action, CongregationType type, CongregationHouseFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action, type);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CongregationLimits.HouseNameMaxLength);
            parameters.Add(Params.CongregationHouse.HouseTypeId, input.HouseTypeId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.CongregationHouse.BishopConsentOn, input.BishopConsentOn, DbType.Date);
            parameters.Add(Params.CongregationHouse.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.CongregationHouse.ClosedOn, input.ClosedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: CongregationLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: CongregationLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.CongregationHouse.Phone, input.Phone, DbType.String, size: CongregationLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: CongregationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.NotesMaxLength);
            parameters.Add(Params.CongregationHouse.IsActive, input.IsActive, DbType.Boolean);
            return parameters;
        }

        #endregion Helpers
    }
}
