namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationAssignment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationAssignmentRepository for the DPCommon library (the assignments of the members of a congregation present in a
    /// diocese, RC7).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationAssignment_Manage through IDapperHandler with the diocese of UserContextData and the type of the calling menu, never values of the
    ///   request; only Result DTOs leave this layer.
    /// </summary>
    public class CongregationAssignmentRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationAssignmentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the assignments of a presence or of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Assignments tab of Congregation Details (presence) or of Member Details (member).
        /// Request Flow: ICongregationAssignmentService.GetListAsync() -> ICongregationAssignmentRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A presence or member of another diocese or type gives an empty page; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationAssignmentManage with ActionId DefaultNumber.Six (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationAssignmentListResult.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence or the member, paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationAssignmentListResult>> GetListAsync(CongregationType type, CongregationAssignmentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Six, type);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.MemberId, query.MemberId, DbType.Int32);
            parameters.Add(Params.CongregationAssignment.AssignmentKind, query.AssignmentKind, DbType.Byte);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationAssignmentManage, parameters, async grid => new PagedResult<CongregationAssignmentListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationAssignmentListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one assignment.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Assignment dialog.
        /// Request Flow: ICongregationAssignmentService.GetByIdAsync() -> ICongregationAssignmentRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An assignment of another diocese or type, or of an unlinked member, gives no row.
        /// Repository Interaction: Runs StoredProcedure.CongregationAssignmentManage with ActionId DefaultNumber.Five (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The assignment, or null.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>The assignment, or null when it is not found.</returns>
        public async Task<CongregationAssignmentDetailResult?> GetByIdAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Five, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<CongregationAssignmentDetailResult>(StoredProcedure.CongregationAssignmentManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the targets, the roles and (kind 6) the countries of one kind for the assignment dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: The kind-driven Place, Role and Country selects of the assignment dialog (never every parish in the browser).
        /// Request Flow: ICongregationAssignmentService.GetTargetOptionsAsync() -> ICongregationAssignmentRepository.GetTargetOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Kind 1 the active houses of the presence, kinds 2 and 4 at most CongregationLimits.TargetOptionsMaxRows live, active institutions of the register
        /// (any owner) or parishes of the diocese by prefix, no target for kinds 5 and 6 or the retired kind 3; a presence of another diocese or type gives no target.
        /// Repository Interaction: Runs StoredProcedure.CongregationAssignmentManage with ActionId DefaultNumber.Seven (target options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The targets, roles and countries.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, the kind and the search text.</param>
        /// <returns>The options.</returns>
        public async Task<CongregationAssignmentOptionsResult> GetTargetOptionsAsync(CongregationType type, CongregationAssignmentTargetQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Seven, type);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.CongregationAssignment.AssignmentKind, query.AssignmentKind, DbType.Byte);
            parameters.Add(Params.Common.PageSize, CongregationLimits.TargetOptionsMaxRows, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationAssignmentManage, parameters, async grid => new CongregationAssignmentOptionsResult
            {
                Targets = [.. await grid.ReadAsync<CongregationAssignmentTargetResult>()],
                Roles = [.. await grid.ReadAsync<CongregationLookupOptionResult>()],
                Countries = [.. await grid.ReadAsync<CongregationLookupOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the active job roles of one institution of the diocese for the Job Role select of the assignment dialog (kind 2 Institution, IN32).
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Role select, filled when an institution is chosen.
        /// Request Flow: ICongregationAssignmentService.GetJobRoleOptionsAsync() -> ICongregationAssignmentRepository.GetJobRoleOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A presence of another diocese or type, or an institution outside the diocese, gives no row.
        /// Repository Interaction: Runs StoredProcedure.CongregationAssignmentManage with ActionId DefaultNumber.Eight (job roles) through IDapperHandler.QueryAsync.
        /// Response Details: The job roles (Id, Name) in display order.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence and the institution.</param>
        /// <returns>The job roles.</returns>
        public async Task<IReadOnlyList<CongregationLookupOptionResult>> GetJobRoleOptionsAsync(CongregationType type, CongregationAssignmentJobRoleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Eight, type);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.CongregationAssignment.InstitutionId, query.InstitutionId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<CongregationLookupOptionResult>(StoredProcedure.CongregationAssignmentManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an assignment to a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Assignment dialog.
        /// Request Flow: ICongregationAssignmentService.AddAsync() -> ICongregationAssignmentRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a member of another diocese or type (0), a target not valid for the kind or the diocese (-5), a role of another kind or Other
        /// without a note (-6), dates out of order (-7) and a second current residence (-98); the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationAssignmentManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member and the assignment fields.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        public async Task<int> AddAsync(CongregationType type, CongregationAssignmentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.One, type, input);
            parameters.Add(Params.Common.MemberId, input.MemberId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationAssignmentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an assignment.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Assignment dialog.
        /// Request Flow: ICongregationAssignmentService.UpdateAsync() -> ICongregationAssignmentRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The refusals of the insert, plus a start after the end of an ended assignment (-7); the member never changes; the editor is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationAssignmentManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 updated, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The assignment and its fields.</param>
        /// <returns>1 updated, or a refusal code.</returns>
        public async Task<int> UpdateAsync(CongregationType type, CongregationAssignmentUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.Two, type, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationAssignmentManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Ends an assignment.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the End Assignment dialog.
        /// Request Flow: ICongregationAssignmentService.EndAsync() -> ICongregationAssignmentRepository.EndAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses an assignment of another diocese or type (0), an end before the start (-7) and an assignment already ended (-97).
        /// Repository Interaction: Runs StoredProcedure.CongregationAssignmentManage with ActionId DefaultNumber.Three (end) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 ended, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The assignment and its end date.</param>
        /// <returns>1 ended, or a refusal code.</returns>
        public async Task<int> EndAsync(CongregationType type, CongregationAssignmentEndDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Three, type);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.CongregationAssignment.EndDate, input.EndDate, DbType.Date);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationAssignmentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an assignment.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Assignments tabs (an assignment entered by mistake; one that ended is ended, not deleted).
        /// Request Flow: ICongregationAssignmentService.DeleteAsync() -> ICongregationAssignmentRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An assignment of another diocese or type is not found (0).
        /// Repository Interaction: Runs StoredProcedure.CongregationAssignmentManage with ActionId DefaultNumber.Four (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 deleted, 0 not found.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>1 deleted, 0 not found.</returns>
        public async Task<int> DeleteAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Four, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationAssignmentManage, parameters, CommandType.StoredProcedure);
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
        /// Starts the parameter set of an insert or update with the scope and the assignment fields.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The assignment fields.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Fields(DefaultNumber action, CongregationType type, CongregationAssignmentFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action, type);
            parameters.Add(Params.CongregationAssignment.AssignmentKind, input.AssignmentKind, DbType.Byte);
            parameters.Add(Params.Common.HouseId, input.HouseId, DbType.Int32);
            parameters.Add(Params.CongregationAssignment.InstitutionId, input.InstitutionId, DbType.Int32);
            parameters.Add(Params.CongregationAssignment.InstitutionJobRoleId, input.InstitutionJobRoleId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.CongregationAssignment.PlaceName, input.PlaceName, DbType.String, size: CongregationLimits.PlaceNameMaxLength);
            parameters.Add(Params.CongregationAssignment.PlaceCity, input.PlaceCity, DbType.String, size: CongregationLimits.CityMaxLength);
            parameters.Add(Params.CongregationAssignment.PlaceCountryId, input.PlaceCountryId, DbType.Int32);
            parameters.Add(Params.CongregationAssignment.RoleId, input.RoleId, DbType.Int32);
            parameters.Add(Params.CongregationAssignment.RoleNote, input.RoleNote, DbType.String, size: CongregationLimits.RoleNoteMaxLength);
            parameters.Add(Params.CongregationAssignment.IsTemporary, input.IsTemporary, DbType.Boolean);
            parameters.Add(Params.CongregationAssignment.ExpectedEndDate, input.ExpectedEndDate, DbType.Date);
            parameters.Add(Params.Common.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.NotesMaxLength);
            return parameters;
        }

        #endregion Helpers
    }
}
