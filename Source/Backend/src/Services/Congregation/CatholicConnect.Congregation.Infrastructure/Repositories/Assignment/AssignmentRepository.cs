namespace CatholicConnect.Congregation.Infrastructure.Repositories.Assignment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAssignmentRepository for the Congregation microservice (Congregation portal, RC7).
    /// Infrastructure Responsibility:
    /// - Calls Congregation.usp_Assignment_Manage through IDapperHandler with the scope of the token (UserContextData); the procedure runs the Diocese assignment procedure
    ///   with the member's diocese and type and sets the approval of decision RC19; only Result DTOs leave this layer.
    /// </summary>
    public class AssignmentRepository(IDapperHandler dapperHandler, UserContextData userContext): IAssignmentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the assignments in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Assignments page and the Assignments tab of Member Details.
        /// Request Flow: AssignmentService.GetAssignmentListAsync() -> AssignmentRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; AssignmentQueryDTOValidator ran before the action.
        /// Business Logic: Page and total count in one round trip; a Local Superior reads the current residents' assignments.
        /// Repository Interaction: Runs StoredProcedure.AssignmentManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of AssignmentResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<AssignmentResult>> GetListAsync(AssignmentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.MemberId, query.MemberId, DbType.Int32);
            parameters.Add(Params.Assignment.AssignmentKind, query.AssignmentKind, DbType.Byte);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.ApprovalStatus, query.ApprovalStatus, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.AssignmentManage, parameters, async grid => new PagedResult<AssignmentResult>
            {
                Items = [.. await grid.ReadAsync<AssignmentResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one assignment in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Assignment dialog.
        /// Request Flow: AssignmentService.GetAssignmentByIdAsync() -> AssignmentRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An assignment outside the scope is not found.
        /// Repository Interaction: Runs StoredProcedure.AssignmentManage with ActionId DefaultNumber.Five through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The assignment, or null.
        /// </remarks>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>The assignment, or null when it is not in scope.</returns>
        public async Task<AssignmentResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<AssignmentResult>(StoredProcedure.AssignmentManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the targets, roles and countries of a kind for a presence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the assignment dialog.
        /// Request Flow: AssignmentService.GetTargetOptionsAsync() -> AssignmentRepository.GetTargetOptionsAsync() -> SQL Server.
        /// Validation Details: None; CongregationAssignmentTargetQueryDTO is validated before the action.
        /// Business Logic: The Diocese options of the presence's diocese, at most CongregationLimits.TargetOptionsMaxRows targets (kind 2: the institution picker, live, active
        /// institutions of the diocese of an active presence); empty outside the scope.
        /// Repository Interaction: Runs StoredProcedure.AssignmentManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A CongregationAssignmentOptionsResult.
        /// </remarks>
        /// <param name="query">The presence, the kind and the name prefix.</param>
        /// <returns>The three lists.</returns>
        public async Task<CongregationAssignmentOptionsResult> GetTargetOptionsAsync(CongregationAssignmentTargetQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Assignment.AssignmentKind, query.AssignmentKind, DbType.Byte);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.PageSize, CongregationLimits.TargetOptionsMaxRows, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.AssignmentManage, parameters, async grid => new CongregationAssignmentOptionsResult
            {
                Targets = [.. await grid.ReadAsync<CongregationAssignmentTargetResult>()],
                Roles = [.. await grid.ReadAsync<CongregationLookupOptionResult>()],
                Countries = [.. await grid.ReadAsync<CongregationLookupOptionResult>()]
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the active job roles of one institution of the diocese of a presence in scope (kind 2 Institution, IN32).
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Role select of the assignment dialog.
        /// Request Flow: AssignmentService.GetJobRoleOptionsAsync() -> AssignmentRepository.GetJobRoleOptionsAsync() -> SQL Server.
        /// Validation Details: None; CongregationAssignmentJobRoleQueryDTOValidator ran before the action.
        /// Business Logic: Empty outside the scope, for a withdrawn presence, or for an institution of another diocese.
        /// Repository Interaction: Runs StoredProcedure.AssignmentManage with ActionId DefaultNumber.Eight through IDapperHandler.QueryAsync.
        /// Response Details: The job roles (Id, Name) in display order.
        /// </remarks>
        /// <param name="query">The presence and the institution.</param>
        /// <returns>The job roles.</returns>
        public async Task<IReadOnlyList<CongregationLookupOptionResult>> GetJobRoleOptionsAsync(CongregationAssignmentJobRoleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Eight);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Assignment.InstitutionId, query.InstitutionId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<CongregationLookupOptionResult>(StoredProcedure.AssignmentManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an assignment to a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Assignment dialog (a Provincial).
        /// Request Flow: AssignmentService.AddAssignmentAsync() -> AssignmentRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; CongregationAssignmentDTOValidator ran before the action.
        /// Business Logic: The Diocese rules; kinds 4 and 5, and kind 2 unless the institution is the congregation's own, start Pending (RC19, script 802).
        /// Repository Interaction: Runs StoredProcedure.AssignmentManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier or a CongregationAssignmentOutcome.
        /// </remarks>
        /// <param name="input">The member and the assignment fields.</param>
        /// <returns>The new identifier, or a CongregationAssignmentOutcome.</returns>
        public async Task<int> AddAsync(CongregationAssignmentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.One, input);
            parameters.Add(Params.Common.MemberId, input.MemberId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.AssignmentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an assignment in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Assignment dialog (a Provincial).
        /// Request Flow: AssignmentService.UpdateAssignmentAsync() -> AssignmentRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; CongregationAssignmentUpdateDTOValidator ran before the action.
        /// Business Logic: The Diocese rules; a material change of an assignment that needs approval sets it back to Pending (its staff row then ends).
        /// Repository Interaction: Runs StoredProcedure.AssignmentManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationAssignmentOutcome.
        /// </remarks>
        /// <param name="input">The assignment and its new fields.</param>
        /// <returns>A CongregationAssignmentOutcome.</returns>
        public async Task<int> UpdateAsync(CongregationAssignmentUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.Two, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.AssignmentManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Ends an assignment in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The End Assignment dialog (a Provincial).
        /// Request Flow: AssignmentService.EndAssignmentAsync() -> AssignmentRepository.EndAsync() -> SQL Server.
        /// Validation Details: None; CongregationAssignmentEndDTOValidator ran before the action.
        /// Business Logic: The Diocese rules (-7 before the start, -97 already ended).
        /// Repository Interaction: Runs StoredProcedure.AssignmentManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationAssignmentOutcome.
        /// </remarks>
        /// <param name="input">The assignment and the end date.</param>
        /// <returns>A CongregationAssignmentOutcome.</returns>
        public async Task<int> EndAsync(CongregationAssignmentEndDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Assignment.EndDate, input.EndDate, DbType.Date);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.AssignmentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an assignment in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the assignment rows (a Provincial).
        /// Request Flow: AssignmentService.DeleteAssignmentAsync() -> AssignmentRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An assignment outside the scope answers 0.
        /// Repository Interaction: Runs StoredProcedure.AssignmentManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationAssignmentOutcome.
        /// </remarks>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>A CongregationAssignmentOutcome.</returns>
        public async Task<int> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.AssignmentManage, parameters, CommandType.StoredProcedure);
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
        /// Builds the parameters of an insert or update: the scope and the assignment fields.
        /// </summary>
        /// <param name="action">The action (ActionId) of the procedure.</param>
        /// <param name="input">The assignment fields.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters Fields(DefaultNumber action, CongregationAssignmentFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action);
            parameters.Add(Params.Assignment.AssignmentKind, input.AssignmentKind, DbType.Byte);
            parameters.Add(Params.Assignment.TargetHouseId, input.HouseId, DbType.Int32);
            parameters.Add(Params.Assignment.InstitutionId, input.InstitutionId, DbType.Int32);
            parameters.Add(Params.Assignment.InstitutionJobRoleId, input.InstitutionJobRoleId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.Assignment.PlaceName, input.PlaceName, DbType.String, size: CongregationLimits.PlaceNameMaxLength);
            parameters.Add(Params.Assignment.PlaceCity, input.PlaceCity, DbType.String, size: CongregationLimits.CityMaxLength);
            parameters.Add(Params.Assignment.PlaceCountryId, input.PlaceCountryId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, input.RoleId, DbType.Int32);
            parameters.Add(Params.Assignment.RoleNote, input.RoleNote, DbType.String, size: CongregationLimits.RoleNoteMaxLength);
            parameters.Add(Params.Assignment.IsTemporary, input.IsTemporary, DbType.Boolean);
            parameters.Add(Params.Assignment.ExpectedEndDate, input.ExpectedEndDate, DbType.Date);
            parameters.Add(Params.Common.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.NotesMaxLength);
            return parameters;
        }

        #endregion Helpers
    }
}
