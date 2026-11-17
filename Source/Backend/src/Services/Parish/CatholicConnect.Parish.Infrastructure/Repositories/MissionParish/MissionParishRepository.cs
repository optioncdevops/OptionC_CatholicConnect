namespace CatholicConnect.Parish.Infrastructure.Repositories.MissionParish
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMissionParishRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_MissionParish_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class MissionParishRepository(IDapperHandler dapperHandler, UserContextData userContext): IMissionParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the mission parishes of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid.
        /// Request Flow: IMissionParishService.GetMissionParishListAsync() -> IMissionParishRepository.GetMissionParishListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MissionParishBaseResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MissionParishBaseResult>> GetMissionParishListAsync(MissionParishQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MissionParishManage, parameters, async grid => new PagedResult<MissionParishBaseResult>
            {
                Items = [.. await grid.ReadAsync<MissionParishBaseResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one mission parish of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IMissionParishService.GetMissionParishByIdAsync() -> IMissionParishRepository.GetMissionParishByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A mission parish of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The mission parish, or null.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>The mission parish or null.</returns>
        public async Task<MissionParishResult?> GetMissionParishByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var mission = await dapperHandler.QueryFirstOrDefaultAsync<MissionParishResult>(StoredProcedure.MissionParishManage, parameters, CommandType.StoredProcedure);
            return mission;
        }

        /// <summary>
        /// Reads the lists and the code setting of the form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country and State selects and decide whether the Id field is shown.
        /// Request Flow: IMissionParishService.GetOptionsAsync() -> IMissionParishRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active countries with HasStates, the active states, the diocese's code setting and the main parish's country and state.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists and the setting.
        /// </remarks>
        /// <returns>The lists and the setting.</returns>
        public async Task<MissionParishOptionsResult> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.MissionParishManage, parameters, async grid => new MissionParishOptionsResult
            {
                Countries = [.. await grid.ReadAsync<ProfileCountryOptionResult>()],
                States = [.. await grid.ReadAsync<ProfileStateOptionResult>()],
                Setting = await grid.ReadFirstOrDefaultAsync<MissionParishSettingResult>() ?? new MissionParishSettingResult()
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a mission parish to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IMissionParishService.AddMissionParishAsync() -> IMissionParishRepository.AddMissionParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure generates or checks the code, checks the state and the e-mail and inserts in one transaction.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a MissionParishSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<MissionParishSaveResult> AddMissionParishAsync(MissionParishDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: ParishPlaceLimits.CodeMaxLength);
            AddPlaceParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MissionParishSaveResult>(StoredProcedure.MissionParishManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a mission parish of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IMissionParishService.UpdateMissionParishAsync() -> IMissionParishRepository.UpdateMissionParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure checks the state and the e-mail; the code never changes.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MissionParishSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<MissionParishSaveResult> UpdateMissionParishAsync(MissionParishUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddPlaceParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MissionParishSaveResult>(StoredProcedure.MissionParishManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a mission parish of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IMissionParishService.DeleteMissionParishAsync() -> IMissionParishRepository.DeleteMissionParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure refuses a mission parish of another parish and one with users attached.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MissionParishSaveStatus.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<MissionParishSaveResult> DeleteMissionParishAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MissionParishSaveResult>(StoredProcedure.MissionParishManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Adds the place parameters a mission parish add and update share (the name, patron, dates, address and contact details of ParishPlaceBaseDTO).
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddPlaceParameters(DynamicParameters parameters, ParishPlaceBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ParishPlaceLimits.NameMaxLength);
            parameters.Add(Params.Common.Patron, input.Patron, DbType.String, size: ParishPlaceLimits.NameMaxLength);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: ParishPlaceLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: ParishPlaceLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: ParishPlaceLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: ParishPlaceLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: ParishPlaceLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Landline, input.Landline, DbType.String, size: ParishPlaceLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: ParishPlaceLimits.EmailMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: ParishPlaceLimits.EmailMaxLength);
            parameters.Add(Params.Common.History, input.History, DbType.String, size: ParishPlaceLimits.UnboundedTextSize);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String);
        }

        #endregion Helpers
    }
}
