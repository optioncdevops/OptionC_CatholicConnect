namespace CatholicConnect.Parish.Infrastructure.Repositories.StaffNote
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStaffNoteRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StaffNote_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class StaffNoteRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffNoteRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the notes of a staff member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Notes card of the staff form.
        /// Request Flow: IStaffNoteService.GetNotesAsync() -> IStaffNoteRepository.GetNotesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A staff member of another parish has no rows; latest first; a bounded list returned whole.
        /// Repository Interaction: Runs StoredProcedure.StaffNoteManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryAsync.
        /// Response Details: The notes.
        /// </remarks>
        /// <param name="staffId">The staff member identifier.</param>
        /// <returns>The notes.</returns>
        public async Task<List<StaffNoteResult>> GetNotesAsync(int staffId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.StaffNote.StaffId, staffId, DbType.Int32);
            var notes = await dapperHandler.QueryAsync<StaffNoteResult>(StoredProcedure.StaffNoteManage, parameters, CommandType.StoredProcedure);
            return [.. notes];
        }

        /// <summary>
        /// Reads one note of a staff member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit dialog.
        /// Request Flow: IStaffNoteService.GetNoteByIdAsync() -> IStaffNoteRepository.GetNoteByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A note of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.StaffNoteManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The note, or null.
        /// </remarks>
        /// <param name="id">The note identifier.</param>
        /// <returns>The note, or null.</returns>
        public async Task<StaffNoteResult?> GetNoteByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var note = await dapperHandler.QueryFirstOrDefaultAsync<StaffNoteResult>(StoredProcedure.StaffNoteManage, parameters, CommandType.StoredProcedure);
            return note;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a note on a staff member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog.
        /// Request Flow: IStaffNoteService.AddNoteAsync() -> IStaffNoteRepository.AddNoteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the staff member and the duplicate.
        /// Repository Interaction: Runs StoredProcedure.StaffNoteManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a StaffNoteStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<StaffNoteSaveResult> AddNoteAsync(StaffNoteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.StaffNote.StaffId, input.StaffId, DbType.Int32);
            AddNoteParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StaffNoteSaveResult>(StoredProcedure.StaffNoteManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a note of a staff member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog.
        /// Request Flow: IStaffNoteService.UpdateNoteAsync() -> IStaffNoteRepository.UpdateNoteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure checks the note and the duplicate; the staff member never changes.
        /// Repository Interaction: Runs StoredProcedure.StaffNoteManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a StaffNoteStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<StaffNoteSaveResult> UpdateNoteAsync(StaffNoteUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddNoteParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StaffNoteSaveResult>(StoredProcedure.StaffNoteManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a note of a staff member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Notes card.
        /// Request Flow: IStaffNoteService.DeleteNoteAsync() -> IStaffNoteRepository.DeleteNoteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure refuses a note of another parish.
        /// Repository Interaction: Runs StoredProcedure.StaffNoteManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a StaffNoteStatus.
        /// </remarks>
        /// <param name="id">The note identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<StaffNoteSaveResult> DeleteNoteAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StaffNoteSaveResult>(StoredProcedure.StaffNoteManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Adds the note columns an add and an update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddNoteParameters(DynamicParameters parameters, StaffNoteDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.StaffNote.NoteDate, input.NoteDate, DbType.Date);
            parameters.Add(Params.StaffNote.Title, input.Title, DbType.String, size: StaffNoteLimits.TitleMaxLength);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String);
        }

        #endregion Helpers
    }
}
