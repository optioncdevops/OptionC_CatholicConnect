namespace CatholicConnect.Institution.Infrastructure.Repositories.StaffExit
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStaffExitRepository for the Institution microservice (Exit tab of Staff Details, Institutions phase IN5).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_StaffExit_Manage through IDapperHandler; the institution and the user come from UserContextData (the token), never from the request.
    /// </summary>
    public class StaffExitRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffExitRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the newest exit of the person of a staff row and the person's current state here.
        /// </summary>
        /// <remarks>
        /// Purpose: The Exit tab of Staff Details.
        /// Request Flow: StaffExitService.GetAsync() -> StaffExitRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: UserContextData.InstitutionId scopes the staff row; the exit belongs to the person (PersonKey), so every row of the person finds it.
        /// Repository Interaction: Runs StoredProcedure.StaffExitManage with ActionId DefaultNumber.Three through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The exit (Id null when none yet), or null when the staff row is not found.
        /// </remarks>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>The exit, or null.</returns>
        public async Task<StaffExitResult?> GetAsync(int staffId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.StaffAccess.StaffId, staffId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<StaffExitResult>(StoredProcedure.StaffExitManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the active exit reasons.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reason list of the Exit tab.
        /// Request Flow: StaffExitService.GetReasonsAsync() -> StaffExitRepository.GetReasonsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A fixed list (script 737), the same for every institution.
        /// Repository Interaction: Runs StoredProcedure.StaffExitManage with ActionId DefaultNumber.Four through IDapperHandler.QueryAsync.
        /// Response Details: The reasons in their order.
        /// </remarks>
        /// <returns>The reasons.</returns>
        public async Task<List<StaffTrackingOptionResult>> GetReasonsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<StaffTrackingOptionResult>(StoredProcedure.StaffExitManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an exit: ends every current staff row of the person and switches the login off in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Record Exit button of the Exit tab.
        /// Request Flow: StaffExitService.AddAsync() -> StaffExitRepository.AddAsync() -> SQL Server.
        /// Validation Details: StaffExitDTOValidator ran before the action.
        /// Business Logic: The institution, the caller (Admin rule) and CreatedBy come from UserContextData; the rules of 727 for a row with a login apply in the procedure.
        /// Repository Interaction: Runs StoredProcedure.StaffExitManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new exit identifier, or a refusal (0, -1, -2, -4, -7, -9, -11).
        /// </remarks>
        /// <param name="input">The staff row, the date and the fields.</param>
        /// <returns>The new exit identifier, or a StaffExitOutcome refusal.</returns>
        public async Task<int> AddAsync(StaffExitDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.StaffAccess.StaffId, input.StaffId, DbType.Int32);
            parameters.Add(Params.StaffExit.ExitOn, input.ExitOn, DbType.Date);
            parameters.Add(Params.StaffExit.ExitReasonId, input.ExitReasonId, DbType.Int32);
            parameters.Add(Params.StaffExit.EligibleToRehire, input.EligibleToRehire, DbType.Boolean);
            parameters.Add(Params.StaffRecognition.Note, input.Note, DbType.String, size: StaffTrackingLimits.NotesMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffExitManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the reason, the rehire flag and the note of an exit.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of a recorded exit.
        /// Request Flow: StaffExitService.UpdateAsync() -> StaffExitRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: StaffExitUpdateDTOValidator ran before the action.
        /// Business Logic: UpdatedBy comes from UserContextData; the date is kept (the staff rows ended on it).
        /// Repository Interaction: Runs StoredProcedure.StaffExitManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a refusal (0, -4, -1 not the Admin while a row the exit ended was marked Admin or had a login).
        /// </remarks>
        /// <param name="input">The exit and the fields.</param>
        /// <returns>The StaffExitOutcome.</returns>
        public async Task<int> UpdateAsync(StaffExitUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.StaffExit.ExitReasonId, input.ExitReasonId, DbType.Int32);
            parameters.Add(Params.StaffExit.EligibleToRehire, input.EligibleToRehire, DbType.Boolean);
            parameters.Add(Params.StaffRecognition.Note, input.Note, DbType.String, size: StaffTrackingLimits.NotesMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffExitManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
