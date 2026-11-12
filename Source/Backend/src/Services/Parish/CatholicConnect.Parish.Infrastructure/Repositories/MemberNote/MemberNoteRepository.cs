namespace CatholicConnect.Parish.Infrastructure.Repositories.MemberNote
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMemberNoteRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_MemberNote_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class MemberNoteRepository(IDapperHandler dapperHandler, UserContextData userContext): IMemberNoteRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the notes of a member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Notes card of the member form.
        /// Request Flow: IMemberNoteService.GetNotesAsync() -> IMemberNoteRepository.GetNotesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A member of another parish has no rows; latest first; a bounded list returned whole.
        /// Repository Interaction: Runs StoredProcedure.MemberNoteManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryAsync.
        /// Response Details: The notes.
        /// </remarks>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>The notes.</returns>
        public async Task<List<MemberNoteResult>> GetNotesAsync(int memberId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.MemberNote.MemberId, memberId, DbType.Int32);
            var notes = await dapperHandler.QueryAsync<MemberNoteResult>(StoredProcedure.MemberNoteManage, parameters, CommandType.StoredProcedure);
            return [.. notes];
        }

        /// <summary>
        /// Reads one note of a member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit dialog.
        /// Request Flow: IMemberNoteService.GetNoteByIdAsync() -> IMemberNoteRepository.GetNoteByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A note of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.MemberNoteManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The note, or null.
        /// </remarks>
        /// <param name="id">The note identifier.</param>
        /// <returns>The note, or null.</returns>
        public async Task<MemberNoteResult?> GetNoteByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var note = await dapperHandler.QueryFirstOrDefaultAsync<MemberNoteResult>(StoredProcedure.MemberNoteManage, parameters, CommandType.StoredProcedure);
            return note;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a note on a member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog.
        /// Request Flow: IMemberNoteService.AddNoteAsync() -> IMemberNoteRepository.AddNoteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the member and the duplicate.
        /// Repository Interaction: Runs StoredProcedure.MemberNoteManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a MemberNoteStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<MemberNoteSaveResult> AddNoteAsync(MemberNoteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.MemberNote.MemberId, input.MemberId, DbType.Int32);
            AddNoteParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MemberNoteSaveResult>(StoredProcedure.MemberNoteManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a note of a member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog.
        /// Request Flow: IMemberNoteService.UpdateNoteAsync() -> IMemberNoteRepository.UpdateNoteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure checks the note and the duplicate; the member never changes.
        /// Repository Interaction: Runs StoredProcedure.MemberNoteManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MemberNoteStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<MemberNoteSaveResult> UpdateNoteAsync(MemberNoteUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddNoteParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MemberNoteSaveResult>(StoredProcedure.MemberNoteManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a note of a member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Notes card.
        /// Request Flow: IMemberNoteService.DeleteNoteAsync() -> IMemberNoteRepository.DeleteNoteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure refuses a note of another parish.
        /// Repository Interaction: Runs StoredProcedure.MemberNoteManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MemberNoteStatus.
        /// </remarks>
        /// <param name="id">The note identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<MemberNoteSaveResult> DeleteNoteAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MemberNoteSaveResult>(StoredProcedure.MemberNoteManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Adds the note columns an add and an update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddNoteParameters(DynamicParameters parameters, MemberNoteDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.MemberNote.NoteDate, input.NoteDate, DbType.Date);
            parameters.Add(Params.MemberNote.Title, input.Title, DbType.String, size: MemberNoteLimits.TitleMaxLength);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String);
        }

        #endregion Helpers
    }
}
