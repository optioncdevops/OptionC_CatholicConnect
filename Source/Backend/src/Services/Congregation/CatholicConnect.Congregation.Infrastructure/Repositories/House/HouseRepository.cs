namespace CatholicConnect.Congregation.Infrastructure.Repositories.House
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IHouseRepository for the Congregation microservice (Congregation portal, RC7).
    /// Infrastructure Responsibility:
    /// - Calls Congregation.usp_House_Manage through IDapperHandler with the scope of the token (UserContextData: congregation, province, house); the procedure runs the
    ///   Diocese house procedure with the presence's diocese and type; only Result DTOs leave this layer.
    /// </summary>
    public class HouseRepository(IDapperHandler dapperHandler, UserContextData userContext): IHouseRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the house types, the houses in scope and the parishes of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The house picker of the Users page (no presence) and the house / parish selects of the portal forms.
        /// Request Flow: HouseService.GetHouseOptionsAsync() -> HouseRepository.GetHouseOptionsAsync() -> SQL Server.
        /// Validation Details: None; HouseOptionQueryDTOValidator ran before the action.
        /// Business Logic: Three result sets in one round trip; a presence outside the scope gives no house and no parish.
        /// Repository Interaction: Runs StoredProcedure.PortalManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A HouseOptionsResult.
        /// </remarks>
        /// <param name="query">The optional presence and parish name prefix.</param>
        /// <returns>The three lists.</returns>
        public async Task<HouseOptionsResult> GetHouseOptionsAsync(HouseOptionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.HouseId, userContext.HouseId > 0 ? userContext.HouseId : null, DbType.Int32);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.PortalManage, parameters, async grid => new HouseOptionsResult
            {
                HouseTypes = [.. await grid.ReadAsync<LookupOptionResult>()],
                Houses = [.. await grid.ReadAsync<HouseOptionResult>()],
                Parishes = [.. await grid.ReadAsync<ParishOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads one page of the houses in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Houses page of the portal.
        /// Request Flow: HouseService.GetHouseListAsync() -> HouseRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; HouseQueryDTOValidator ran before the action.
        /// Business Logic: Page and total count in one round trip; a Local Superior sees the own house only.
        /// Repository Interaction: Runs StoredProcedure.HouseManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of HouseListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort, presence and active values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<HouseListResult>> GetListAsync(HouseQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.HouseManage, parameters, async grid => new PagedResult<HouseListResult>
            {
                Items = [.. await grid.ReadAsync<HouseListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one house in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the house form of the portal.
        /// Request Flow: HouseService.GetHouseByIdAsync() -> HouseRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A house outside the scope is not found.
        /// Repository Interaction: Runs StoredProcedure.HouseManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The Diocese house detail, or null.
        /// </remarks>
        /// <param name="id">The house identifier.</param>
        /// <returns>The house, or null when it is not in scope.</returns>
        public async Task<CongregationHouseDetailResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<CongregationHouseDetailResult>(StoredProcedure.HouseManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a house to a presence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add House form of the portal.
        /// Request Flow: HouseService.AddHouseAsync() -> HouseRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; CongregationHouseDTOValidator ran before the action.
        /// Business Logic: The procedure refuses a presence outside the scope (0) and applies the Diocese house rules.
        /// Repository Interaction: Runs StoredProcedure.HouseManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier or a CongregationHouseOutcome.
        /// </remarks>
        /// <param name="input">The presence and the house fields.</param>
        /// <returns>The new identifier, or a CongregationHouseOutcome.</returns>
        public async Task<int> AddAsync(CongregationHouseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.One, input);
            parameters.Add(Params.Common.PresenceId, input.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.HouseManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a house in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit House form of the portal (a Local Superior: the own house only).
        /// Request Flow: HouseService.UpdateHouseAsync() -> HouseRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; CongregationHouseUpdateDTOValidator ran before the action.
        /// Business Logic: A house outside the scope answers 0.
        /// Repository Interaction: Runs StoredProcedure.HouseManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationHouseOutcome.
        /// </remarks>
        /// <param name="input">The house and its new fields.</param>
        /// <returns>A CongregationHouseOutcome.</returns>
        public async Task<int> UpdateAsync(CongregationHouseUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.Two, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.HouseManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a house in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Houses page.
        /// Request Flow: HouseService.DeleteHouseAsync() -> HouseRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Refused with current residents (-4); a house outside the scope answers 0.
        /// Repository Interaction: Runs StoredProcedure.HouseManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationHouseOutcome.
        /// </remarks>
        /// <param name="id">The house identifier.</param>
        /// <returns>A CongregationHouseOutcome.</returns>
        public async Task<int> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.HouseManage, parameters, CommandType.StoredProcedure);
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
        /// Builds the parameters of an insert or update: the scope and the house fields.
        /// </summary>
        /// <param name="action">The action (ActionId) of the procedure.</param>
        /// <param name="input">The house fields.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters Fields(DefaultNumber action, CongregationHouseFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CongregationLimits.HouseNameMaxLength);
            parameters.Add(Params.House.HouseTypeId, input.HouseTypeId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.House.BishopConsentOn, input.BishopConsentOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.House.ClosedOn, input.ClosedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: CongregationLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: CongregationLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: CongregationLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: CongregationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.NotesMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            return parameters;
        }

        #endregion Helpers
    }
}
