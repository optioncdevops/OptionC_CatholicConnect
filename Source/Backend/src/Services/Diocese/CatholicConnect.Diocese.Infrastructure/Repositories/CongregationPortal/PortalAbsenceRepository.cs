namespace CatholicConnect.Diocese.Infrastructure.Repositories.CongregationPortal
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPortalAbsenceRepository for the Diocese microservice (Congregation portal, RC7).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationPortalAbsence_Manage through IDapperHandler with the scope of the token (UserContextData); the procedure runs the Diocese absence procedure with
    ///   the member's diocese and type; only Result DTOs leave this layer.
    /// </summary>
    public class PortalAbsenceRepository(IDapperHandler dapperHandler, UserContextData userContext): IPortalAbsenceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the absences in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Away And Abroad page and the tab of Member Details.
        /// Request Flow: PortalAbsenceService.GetAbsenceListAsync() -> PortalAbsenceRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; PortalAbsenceQueryDTOValidator ran before the action.
        /// Business Logic: Page and total count in one round trip; a Local Superior sees the current residents' absences.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalAbsenceManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PortalAbsenceResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PortalAbsenceResult>> GetListAsync(PortalAbsenceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.MemberId, query.MemberId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationPortalAbsenceManage, parameters, async grid => new PagedResult<PortalAbsenceResult>
            {
                Items = [.. await grid.ReadAsync<PortalAbsenceResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one absence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Absence dialog.
        /// Request Flow: PortalAbsenceService.GetAbsenceByIdAsync() -> PortalAbsenceRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An absence outside the scope is not found.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalAbsenceManage with ActionId DefaultNumber.Five through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The absence, or null.
        /// </remarks>
        /// <param name="id">The absence identifier.</param>
        /// <returns>The absence, or null when it is not in scope.</returns>
        public async Task<PortalAbsenceResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<PortalAbsenceResult>(StoredProcedure.CongregationPortalAbsenceManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the purposes, the countries and the country of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the absence dialog.
        /// Request Flow: PortalAbsenceService.GetAbsenceOptionsAsync() -> PortalAbsenceRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None; PortalAbsenceOptionQueryDTOValidator ran before the action.
        /// Business Logic: Three result sets; the diocese country is null without a presence in scope.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalAbsenceManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A CongregationAbsenceOptionsResult.
        /// </remarks>
        /// <param name="query">The optional presence.</param>
        /// <returns>The options.</returns>
        public async Task<CongregationAbsenceOptionsResult> GetOptionsAsync(PortalAbsenceOptionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationPortalAbsenceManage, parameters, async grid => new CongregationAbsenceOptionsResult
            {
                Purposes = [.. await grid.ReadAsync<CongregationLookupOptionResult>()],
                Countries = [.. await grid.ReadAsync<CongregationLookupOptionResult>()],
                DioceseCountryId = await grid.ReadSingleOrDefaultAsync<int?>()
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an absence of a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Absence dialog (a Provincial, or a Local Superior for a resident).
        /// Request Flow: PortalAbsenceService.AddAbsenceAsync() -> PortalAbsenceRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; CongregationAbsenceDTOValidator ran before the action.
        /// Business Logic: The Diocese rules (overlap, dates, purpose, country).
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalAbsenceManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier or a CongregationAbsenceOutcome.
        /// </remarks>
        /// <param name="input">The member and the absence fields.</param>
        /// <returns>The new identifier, or a CongregationAbsenceOutcome.</returns>
        public async Task<int> AddAsync(CongregationAbsenceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.One, input);
            parameters.Add(Params.Common.MemberId, input.MemberId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPortalAbsenceManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an absence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Absence dialog.
        /// Request Flow: PortalAbsenceService.UpdateAbsenceAsync() -> PortalAbsenceRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; CongregationAbsenceUpdateDTOValidator ran before the action.
        /// Business Logic: The Diocese rules; an absence outside the scope answers 0.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalAbsenceManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationAbsenceOutcome.
        /// </remarks>
        /// <param name="input">The absence and its new fields.</param>
        /// <returns>A CongregationAbsenceOutcome.</returns>
        public async Task<int> UpdateAsync(CongregationAbsenceUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.Two, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPortalAbsenceManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records the return of an absence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Record Return dialog.
        /// Request Flow: PortalAbsenceService.RecordReturnAsync() -> PortalAbsenceRepository.RecordReturnAsync() -> SQL Server.
        /// Validation Details: None; CongregationAbsenceReturnDTOValidator ran before the action.
        /// Business Logic: The Diocese rules (-7 before the start, -97 already returned, -98 overlap).
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalAbsenceManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationAbsenceOutcome.
        /// </remarks>
        /// <param name="input">The absence and the return date.</param>
        /// <returns>A CongregationAbsenceOutcome.</returns>
        public async Task<int> RecordReturnAsync(CongregationAbsenceReturnDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.PortalAbsence.ReturnDate, input.ReturnDate, DbType.Date);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPortalAbsenceManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an absence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the absence rows.
        /// Request Flow: PortalAbsenceService.DeleteAbsenceAsync() -> PortalAbsenceRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An absence outside the scope answers 0.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalAbsenceManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationAbsenceOutcome.
        /// </remarks>
        /// <param name="id">The absence identifier.</param>
        /// <returns>A CongregationAbsenceOutcome.</returns>
        public async Task<int> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPortalAbsenceManage, parameters, CommandType.StoredProcedure);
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
        /// Builds the parameters of an insert or update: the scope and the absence fields.
        /// </summary>
        /// <param name="action">The action (ActionId) of the procedure.</param>
        /// <param name="input">The absence fields.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters Fields(DefaultNumber action, CongregationAbsenceFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action);
            parameters.Add(Params.PortalAbsence.AbsencePurposeId, input.AbsencePurposeId, DbType.Int32);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: CongregationLimits.CityMaxLength);
            parameters.Add(Params.PortalAbsence.HostInstitution, input.HostInstitution, DbType.String, size: CongregationLimits.HostInstitutionMaxLength);
            parameters.Add(Params.PortalAbsence.AddressAbroad, input.AddressAbroad, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.PortalAbsence.ContactPhone, input.ContactPhone, DbType.String, size: CongregationLimits.PhoneMaxLength);
            parameters.Add(Params.Common.ContactEmail, input.ContactEmail, DbType.String, size: CongregationLimits.EmailMaxLength);
            parameters.Add(Params.Common.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.PortalAbsence.ExpectedReturnDate, input.ExpectedReturnDate, DbType.Date);
            parameters.Add(Params.PortalAbsence.ReturnDate, input.ReturnDate, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.NotesMaxLength);
            return parameters;
        }

        #endregion Helpers
    }
}
