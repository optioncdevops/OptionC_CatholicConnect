namespace CatholicConnect.Diocese.Infrastructure.Repositories.Vicariate
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IVicariateRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Vicariate_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class VicariateRepository(IDapperHandler dapperHandler, UserContextData userContext): IVicariateRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's vicariates.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate list.
        /// Request Flow: IVicariateService.GetVicariateListAsync() -> IVicariateRepository.GetVicariateListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of VicariateBaseResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<VicariateBaseResult>> GetVicariateListAsync(VicariateQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.VicariateManage, parameters, async grid => new PagedResult<VicariateBaseResult>
            {
                Items = [.. await grid.ReadAsync<VicariateBaseResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate edit form.
        /// Request Flow: IVicariateService.GetVicariateByIdAsync() -> IVicariateRepository.GetVicariateByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId, so a vicariate of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The vicariate, or null.
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>The vicariate or null.</returns>
        public async Task<VicariateResult?> GetVicariateByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var vicariate = await dapperHandler.QueryFirstOrDefaultAsync<VicariateResult>(StoredProcedure.VicariateManage, parameters, CommandType.StoredProcedure);
            return vicariate;
        }

        /// <summary>
        /// Reads the lists of the vicariate form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicar General list and the code setting of the form.
        /// Request Flow: IVicariateService.GetVicariateOptionsAsync() -> IVicariateRepository.GetVicariateOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the two result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Six (form lists) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The vicars and the code setting.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        public async Task<VicariateOptionsResult> GetVicariateOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.VicariateManage, parameters, async grid =>
            {
                List<LookupResult> vicars = [.. await grid.ReadAsync<LookupResult>()];
                var setting = await grid.ReadSingleAsync<VicariateCodeSettingResult>();
                return new VicariateOptionsResult { Vicars = vicars, IsAutoCode = setting.IsAutoCode, VicariatePrefix = setting.VicariatePrefix };
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the parishes that can be added to one vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the picker of "Add Parish To The Vicariate" on the vicariate edit page.
        /// Request Flow: IVicariateService.GetVicariateParishOptionsAsync() -> IVicariateRepository.GetVicariateParishOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId, so only the live main parishes of the diocese that are not in the vicariate are read.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryAsync.
        /// Response Details: The parishes ordered by name (empty when the vicariate is not one of the diocese).
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>The parishes that can be added.</returns>
        public async Task<List<VicariateParishOptionResult>> GetVicariateParishOptionsAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var parishes = await dapperHandler.QueryAsync<VicariateParishOptionResult>(StoredProcedure.VicariateManage, parameters, CommandType.StoredProcedure);
            return [.. parishes];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a vicariate to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IVicariateService.AddVicariateAsync() -> IVicariateRepository.AddVicariateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a negative VicariateSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new vicariate.</param>
        /// <returns>The new identifier, or a negative status.</returns>
        public async Task<int> AddVicariateAsync(VicariateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: VicariateLimits.CodeMaxLength);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: VicariateLimits.NameMaxLength);
            parameters.Add(Params.Vicariate.VicarId, input.VicarId, DbType.Int32);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: VicariateLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Landline, input.Landline, DbType.String, size: VicariateLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: VicariateLimits.EmailMaxLength);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.VicariateManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IVicariateService.UpdateVicariateAsync() -> IVicariateRepository.UpdateVicariateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A VicariateSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<VicariateSaveStatus> UpdateVicariateAsync(VicariateUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: VicariateLimits.NameMaxLength);
            parameters.Add(Params.Vicariate.VicarId, input.VicarId, DbType.Int32);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: VicariateLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Landline, input.Landline, DbType.String, size: VicariateLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: VicariateLimits.EmailMaxLength);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.VicariateManage, parameters, CommandType.StoredProcedure);
            return (VicariateSaveStatus)status;
        }

        /// <summary>
        /// Adds parishes of the diocese to a vicariate.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the picker of "Add Parish To The Vicariate".
        /// Request Flow: IVicariateService.AddParishesToVicariateAsync() -> IVicariateRepository.AddParishesToVicariateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the procedure checks the vicariate and every parish against the diocese.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese, UserContextData.UserId as UpdatedBy and the parish ids as a JSON array
        /// (CommonMethods.SerializeObject).
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Eight through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: VicariateSaveStatus.Done, NotFound, InvalidParish or ParishInOtherVicariate (a parish already in another vicariate is not moved).
        /// </remarks>
        /// <param name="input">The vicariate and the parishes to add.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<VicariateSaveStatus> AddParishesToVicariateAsync(VicariateParishDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.VicariateId, DbType.Int32);
            parameters.Add(Params.Common.ParishIds, CommonMethods.SerializeObject(input.ParishIds), DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.VicariateManage, parameters, CommandType.StoredProcedure);
            return (VicariateSaveStatus)status;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IVicariateService.DeleteVicariateAsync() -> IVicariateRepository.DeleteVicariateAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: VicariateSaveStatus.Done or NotFound.
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<VicariateSaveStatus> DeleteVicariateAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.VicariateManage, parameters, CommandType.StoredProcedure);
            return (VicariateSaveStatus)status;
        }

        #endregion DELETE Methods
    }
}
