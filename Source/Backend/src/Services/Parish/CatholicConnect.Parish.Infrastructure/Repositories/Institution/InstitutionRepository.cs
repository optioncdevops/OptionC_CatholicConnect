namespace CatholicConnect.Parish.Infrastructure.Repositories.Institution
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInstitutionRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Institution_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class InstitutionRepository(IDapperHandler dapperHandler, UserContextData userContext): IInstitutionRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the institutions of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid.
        /// Request Flow: IInstitutionService.GetInstitutionListAsync() -> IInstitutionRepository.GetInstitutionListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of InstitutionListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<InstitutionListResult>> GetInstitutionListAsync(InstitutionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionManage, parameters, async grid => new PagedResult<InstitutionListResult>
            {
                Items = [.. await grid.ReadAsync<InstitutionListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one institution of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IInstitutionService.GetInstitutionByIdAsync() -> IInstitutionRepository.GetInstitutionByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An institution of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The institution, or null.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The institution or null.</returns>
        public async Task<InstitutionResult?> GetInstitutionByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var institution = await dapperHandler.QueryFirstOrDefaultAsync<InstitutionResult>(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure);
            return institution;
        }

        /// <summary>
        /// Reads the lists of the institution form and of the office bearer dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country, State, Role and Member Type selects and the defaults of a new form.
        /// Request Flow: IInstitutionService.GetOptionsAsync() -> IInstitutionRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active countries with HasStates, the active states, the management roles, the person types and the parish's country and state.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<InstitutionOptionsResult> GetOptionsAsync()
        {
            var parameters = Scope(DefaultNumber.Six);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionManage, parameters, async grid => new InstitutionOptionsResult
            {
                Countries = [.. await grid.ReadAsync<ProfileCountryOptionResult>()],
                States = [.. await grid.ReadAsync<ProfileStateOptionResult>()],
                ManagementRoles = [.. await grid.ReadAsync<LookupResult>()],
                PersonTypes = [.. await grid.ReadAsync<LookupResult>()],
                Defaults = await grid.ReadFirstOrDefaultAsync<InstitutionDefaultsResult>() ?? new InstitutionDefaultsResult()
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an institution to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IInstitutionService.AddInstitutionAsync() -> IInstitutionRepository.AddInstitutionAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the state, the code and the e-mail.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or an InstitutionSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<InstitutionSaveResult> AddInstitutionAsync(InstitutionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            AddInstitutionParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<InstitutionSaveResult>(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an institution of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IInstitutionService.UpdateInstitutionAsync() -> IInstitutionRepository.UpdateInstitutionAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure checks the row, the state, the code and the e-mail.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: an InstitutionSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<InstitutionSaveResult> UpdateInstitutionAsync(InstitutionUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddInstitutionParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<InstitutionSaveResult>(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an institution of the signed-in user's parish with its office bearers.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IInstitutionService.DeleteInstitutionAsync() -> IInstitutionRepository.DeleteInstitutionAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; an institution of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: an InstitutionSaveStatus.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<InstitutionSaveResult> DeleteInstitutionAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<InstitutionSaveResult>(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the parish of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Adds the columns an institution add and update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddInstitutionParameters(DynamicParameters parameters, InstitutionDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: InstitutionLimits.CodeMaxLength);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: InstitutionLimits.NameMaxLength);
            parameters.Add(Params.Institution.IsManagedByParish, input.IsManagedByParish, DbType.Boolean);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Institution.Motto, input.Motto, DbType.String, size: InstitutionLimits.MottoMaxLength);
            parameters.Add(Params.Institution.Vision, input.Vision, DbType.String, size: InstitutionLimits.StatementMaxLength);
            parameters.Add(Params.Institution.Mission, input.Mission, DbType.String, size: InstitutionLimits.StatementMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: InstitutionLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: InstitutionLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: InstitutionLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: InstitutionLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: InstitutionLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Landline, input.Landline, DbType.String, size: InstitutionLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: InstitutionLimits.EmailMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: InstitutionLimits.EmailMaxLength);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String);
        }

        #endregion Helpers
    }
}
