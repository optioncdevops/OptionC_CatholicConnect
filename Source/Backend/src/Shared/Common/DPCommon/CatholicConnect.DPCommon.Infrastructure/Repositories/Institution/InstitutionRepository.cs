namespace CatholicConnect.DPCommon.Infrastructure.Repositories.Institution
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInstitutionRepository for the DPCommon library (the institution register of the Diocese portal, phase IN0).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_Institution_Manage through IDapperHandler with the diocese and the user of UserContextData, never values of the request; only Result DTOs leave this layer.
    /// </summary>
    public class InstitutionRepository(IDapperHandler dapperHandler, UserContextData userContext): IInstitutionRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the institutions of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions list.
        /// Request Flow: IInstitutionService.GetListAsync() -> IInstitutionRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The page and the total count come in one round trip; the sort column is matched against the procedure's whitelist.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of InstitutionListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort, owner kind, type, status and owning presence (SponsorPresenceId) filters and the Parish portal tab (ParishRelation).</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<InstitutionListResult>> GetListAsync(InstitutionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.SponsorKind, query.SponsorKind, DbType.Byte);
            parameters.Add(Params.Common.InstitutionTypeId, query.InstitutionTypeId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.ParishRelation, query.ParishRelation, DbType.Byte);
            parameters.Add(Params.Institution.SponsorPresenceId, query.SponsorPresenceId, DbType.Int32);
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
        /// Reads one institution.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institution Details page and the Edit Institution form.
        /// Request Flow: IInstitutionService.GetByIdAsync() -> IInstitutionRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An institution of another diocese gives no row; one of any owner kind of the diocese is read (decision IN6).
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The institution, or null.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The institution, or null.</returns>
        public async Task<InstitutionDetailResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<InstitutionDetailResult>(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the lists of the institution forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type and Parish selects of the form and the filters of the list.
        /// Request Flow: IInstitutionService.GetOptionsAsync() -> IInstitutionRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active types, the live parishes of the diocese, the job role categories and the document types.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The four lists.
        /// </remarks>
        /// <returns>The types, parishes, job role categories and document types.</returns>
        public async Task<InstitutionOptionsResult> GetOptionsAsync()
        {
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionManage, Scope(DefaultNumber.Six), async grid => new InstitutionOptionsResult
            {
                Types = [.. await grid.ReadAsync<InstitutionLookupResult>()],
                Parishes = [.. await grid.ReadAsync<InstitutionParishOptionResult>()],
                RoleCategories = [.. await grid.ReadAsync<InstitutionLookupResult>()],
                DocumentTypes = [.. await grid.ReadAsync<InstitutionLookupResult>()],
                Owners = [.. await grid.ReadAsync<InstitutionOwnerOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the live institutions of the diocese whose name is the same as or similar to a name.
        /// </summary>
        /// <remarks>
        /// Purpose: The similar-name warning of the institution form (decision IN26).
        /// Request Flow: IInstitutionService.GetSimilarAsync() -> IInstitutionRepository.GetSimilarAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The same key, the same key without the letter s, or one key inside the other; the institution being edited is left out.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Seven (similar names) through IDapperHandler.QueryAsync.
        /// Response Details: At most ten institutions.
        /// </remarks>
        /// <param name="query">The name and the institution being edited.</param>
        /// <returns>At most ten institutions.</returns>
        public async Task<List<InstitutionSimilarResult>> GetSimilarAsync(InstitutionSimilarQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.Common.Name, query.Name, DbType.String, size: InstitutionRegisterLimits.NameMaxLength);
            parameters.Add(Params.Common.Id, query.Id, DbType.Int32);
            parameters.Add(Params.Institution.SponsorPresenceId, query.SponsorPresenceId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<InstitutionSimilarResult>(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads the current Admins of an institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Administrators tab of the Institution Details page.
        /// Request Flow: IInstitutionService.GetAdministratorsAsync() -> IInstitutionRepository.GetAdministratorsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An institution of another diocese gives no rows.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Ten (administrators) through IDapperHandler.QueryAsync.
        /// Response Details: The Admins.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The Admins.</returns>
        public async Task<List<InstitutionAdministratorResult>> GetAdministratorsAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Ten);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<InstitutionAdministratorResult>(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an institution with its starter job roles and its first Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Institution page.
        /// Request Flow: IInstitutionService.AddAsync() -> IInstitutionRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: One transaction in the procedure (the institution, the job roles of its type, the Admin's staff row); the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or the refusal code.
        /// </remarks>
        /// <param name="input">The owner fields and the first Admin.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        public async Task<int> AddAsync(InstitutionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.One, input);
            parameters.Add(Params.Institution.AdminFirstName, input.AdminFirstName, DbType.String, size: InstitutionRegisterLimits.PersonNameMaxLength);
            parameters.Add(Params.Institution.AdminLastName, input.AdminLastName, DbType.String, size: InstitutionRegisterLimits.PersonNameMaxLength);
            parameters.Add(Params.Institution.AdminEmail, input.AdminEmail, DbType.String, size: InstitutionRegisterLimits.EmailMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the owner fields of an institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Institution page.
        /// Request Flow: IInstitutionService.UpdateAsync() -> IInstitutionRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The institution's own fields are never touched (decision IN22); the editor is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 updated, or the refusal code.
        /// </remarks>
        /// <param name="input">The institution and its owner fields.</param>
        /// <returns>1 updated, or a refusal code.</returns>
        public async Task<int> UpdateAsync(InstitutionUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.Two, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Closes an institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Close Institution dialog (decision IN21).
        /// Request Flow: IInstitutionService.CloseAsync() -> IInstitutionRepository.CloseAsync() -> SQL Server.
        /// Validation Details: None; the dialog was validated before the action ran.
        /// Business Logic: Sets the closing date and reason and makes the institution inactive; the editor is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Eight (close) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 closed, or the refusal code.
        /// </remarks>
        /// <param name="input">The institution, the date and the reason.</param>
        /// <returns>1 closed, or a refusal code.</returns>
        public async Task<int> CloseAsync(InstitutionCloseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Eight);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Institution.ClosedOn, input.ClosedOn, DbType.Date);
            parameters.Add(Params.Institution.ClosedReason, input.ClosedReason, DbType.String, size: InstitutionRegisterLimits.ClosedReasonMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reopens a closed institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reopen action of the Institution Details page.
        /// Request Flow: IInstitutionService.ReopenAsync() -> IInstitutionRepository.ReopenAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Clears the closing date and reason; the editor is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Nine (reopen) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 reopened, or the refusal code.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>1 reopened, or a refusal code.</returns>
        public async Task<int> ReopenAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Nine);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Institutions list.
        /// Request Flow: IInstitutionService.DeleteAsync() -> IInstitutionRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An institution with current staff other than its Admin is refused (-4: close it instead); the editor is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InstitutionManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 deleted, or the refusal code.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>1 deleted, or a refusal code.</returns>
        public async Task<int> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the portal of the signed-in user (the diocese; the parish on the Parish portal; the congregation on the
        /// Congregation portal), all from the token.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, ConversionHelper.ToPositiveIdOrNull(userContext.DioceseId), DbType.Int32);
            parameters.Add(Params.Common.ParishId, ConversionHelper.ToPositiveIdOrNull(userContext.ParishId), DbType.Int32);
            parameters.Add(Params.Common.CongregationId, ConversionHelper.ToPositiveIdOrNull(userContext.CongregationId), DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, ConversionHelper.ToPositiveIdOrNull(userContext.ProvinceId), DbType.Int32);
            parameters.Add(Params.Common.HouseId, ConversionHelper.ToPositiveIdOrNull(userContext.HouseId), DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Starts the parameter set of an insert or update with the scope and every owner field.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="input">The owner fields.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Fields(DefaultNumber action, InstitutionOwnerDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: InstitutionRegisterLimits.NameMaxLength);
            parameters.Add(Params.Institution.Code, input.Code, DbType.String, size: InstitutionRegisterLimits.CodeMaxLength);
            parameters.Add(Params.Common.InstitutionTypeId, input.InstitutionTypeId, DbType.Int32);
            parameters.Add(Params.Common.SponsorKind, input.SponsorKind, DbType.Byte);
            parameters.Add(Params.Institution.SponsorParishId, input.SponsorParishId, DbType.Int32);
            parameters.Add(Params.Institution.SponsorPresenceId, input.SponsorPresenceId, DbType.Int32);
            parameters.Add(Params.Common.LocatedInParishId, input.LocatedInParishId, DbType.Int32);
            parameters.Add(Params.Institution.CatholicRecognitionOn, input.CatholicRecognitionOn, DbType.Date);
            parameters.Add(Params.Institution.EstablishedOn, input.EstablishedOn, DbType.Date);
            return parameters;
        }

        #endregion Helpers
    }
}
