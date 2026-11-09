namespace CatholicConnect.Diocese.Infrastructure.Repositories.MissionParish
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMissionParishRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_MissionParish_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class MissionParishRepository(IDapperHandler dapperHandler, UserContextData userContext): IMissionParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's mission parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the mission parish list.
        /// Request Flow: IMissionParishService.GetMissionParishListAsync() -> IMissionParishRepository.GetMissionParishListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the parish filter as given; reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MissionParishBaseResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MissionParishBaseResult>> GetMissionParishListAsync(MissionParishQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.MissionParish.MainParishId, query.MainParishId, DbType.Int32);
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
        /// Reads one mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the mission parish edit form.
        /// Request Flow: IMissionParishService.GetMissionParishByIdAsync() -> IMissionParishRepository.GetMissionParishByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId, so a mission parish of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The mission parish, or null.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>The mission parish or null.</returns>
        public async Task<MissionParishResult?> GetMissionParishByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var missionParish = await dapperHandler.QueryFirstOrDefaultAsync<MissionParishResult>(StoredProcedure.MissionParishManage, parameters, CommandType.StoredProcedure);
            return missionParish;
        }

        /// <summary>
        /// Reads the lists of the mission parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish, country and state lists and the code setting.
        /// Request Flow: IMissionParishService.GetMissionParishOptionsAsync() -> IMissionParishRepository.GetMissionParishOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the four result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Six (form lists) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists of the form.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        public async Task<MissionParishOptionsResult> GetMissionParishOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.MissionParishManage, parameters, async grid =>
            {
                List<LookupResult> parishes = [.. await grid.ReadAsync<LookupResult>()];
                List<LookupResult> countries = [.. await grid.ReadAsync<LookupResult>()];
                List<StateLookupResult> states = [.. await grid.ReadAsync<StateLookupResult>()];
                var setting = await grid.ReadSingleAsync<CodeSettingResult>();
                return new MissionParishOptionsResult { Parishes = parishes, Countries = countries, States = states, IsAutoCode = setting.IsAutoCode, Prefix = setting.Prefix };
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a mission parish to a parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IMissionParishService.AddMissionParishAsync() -> IMissionParishRepository.AddMissionParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a negative ParishSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new mission parish.</param>
        /// <returns>The new identifier, or a negative status.</returns>
        public async Task<int> AddMissionParishAsync(MissionParishDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: ParishLimits.CodeMaxLength);
            parameters.Add(Params.MissionParish.MainParishId, input.MainParishId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ParishLimits.NameMaxLength);
            parameters.Add(Params.Common.Patron, input.Patron, DbType.String, size: ParishLimits.NameMaxLength);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: ParishLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: ParishLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: ParishLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Landline, input.Landline, DbType.String, size: ParishLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.History, input.History, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MissionParishManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IMissionParishService.UpdateMissionParishAsync() -> IMissionParishRepository.UpdateMissionParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A ParishSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<ParishSaveStatus> UpdateMissionParishAsync(MissionParishUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.MissionParish.MainParishId, input.MainParishId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ParishLimits.NameMaxLength);
            parameters.Add(Params.Common.Patron, input.Patron, DbType.String, size: ParishLimits.NameMaxLength);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: ParishLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: ParishLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: ParishLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Landline, input.Landline, DbType.String, size: ParishLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.History, input.History, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MissionParishManage, parameters, CommandType.StoredProcedure);
            return (ParishSaveStatus)status;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IMissionParishService.DeleteMissionParishAsync() -> IMissionParishRepository.DeleteMissionParishAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: ParishSaveStatus.Done or NotFound.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<ParishSaveStatus> DeleteMissionParishAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MissionParishManage, parameters, CommandType.StoredProcedure);
            return (ParishSaveStatus)status;
        }

        #endregion DELETE Methods
    }
}
