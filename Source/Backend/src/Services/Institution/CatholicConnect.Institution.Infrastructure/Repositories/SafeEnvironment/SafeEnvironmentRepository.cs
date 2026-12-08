namespace CatholicConnect.Institution.Infrastructure.Repositories.SafeEnvironment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISafeEnvironmentRepository for the Institution microservice (Safe Environment, Institutions phase IN5).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_SafeEnvironment_Manage through IDapperHandler; the institution and the user come from UserContextData (the token), never from the request.
    /// </summary>
    public class SafeEnvironmentRepository(IDapperHandler dapperHandler, UserContextData userContext): ISafeEnvironmentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the safe-environment record and status of the person of a staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Safe Environment tab of Staff Details.
        /// Request Flow: SafeEnvironmentService.GetAsync() -> SafeEnvironmentRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: UserContextData.InstitutionId scopes the staff row; the record of any live row of the same person is found (PersonKey).
        /// Repository Interaction: Runs StoredProcedure.SafeEnvironmentManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The record and status, or null when the staff row is not found.
        /// </remarks>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>The record and status, or null.</returns>
        public async Task<SafeEnvironmentResult?> GetAsync(int staffId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.StaffAccess.StaffId, staffId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<SafeEnvironmentResult>(StoredProcedure.SafeEnvironmentManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the stored copy of a record.
        /// </summary>
        /// <remarks>
        /// Purpose: The download of the copy; the stored name comes from the row, never from the request.
        /// Request Flow: SafeEnvironmentService.GetFileAsync() -> SafeEnvironmentRepository.GetFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A record of another institution, or without a copy, is not found.
        /// Repository Interaction: Runs StoredProcedure.SafeEnvironmentManage with ActionId DefaultNumber.Five through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored copy, or null.
        /// </remarks>
        /// <param name="id">The record identifier.</param>
        /// <returns>The stored copy, or null.</returns>
        public async Task<StaffTrackingFileResult?> GetFileAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<StaffTrackingFileResult>(StoredProcedure.SafeEnvironmentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts the record of a person.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of a new safe-environment record, after the service stored the copy.
        /// Request Flow: SafeEnvironmentService.AddAsync() -> SafeEnvironmentRepository.AddAsync() -> SQL Server.
        /// Validation Details: SafeEnvironmentDTOValidator ran before the action.
        /// Business Logic: The institution and CreatedBy come from UserContextData; one live record per person (-2, checked in the procedure).
        /// Repository Interaction: Runs StoredProcedure.SafeEnvironmentManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a refusal (0, -2, -7).
        /// </remarks>
        /// <param name="record">The staff row, the fields and the stored copy.</param>
        /// <returns>The new identifier, or a StaffTrackingOutcome refusal.</returns>
        public async Task<int> AddAsync(SafeEnvironmentRecordDTO record)
        {
            ArgumentNullException.ThrowIfNull(record);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.StaffAccess.StaffId, record.StaffId, DbType.Int32);
            parameters.Add(Params.SafeEnvironment.BackgroundCheckOn, record.BackgroundCheckOn, DbType.Date);
            parameters.Add(Params.SafeEnvironment.BackgroundCheckResult, record.BackgroundCheckResult, DbType.Byte);
            parameters.Add(Params.SafeEnvironment.TrainingProgram, record.TrainingProgram, DbType.String, size: StaffTrackingLimits.TrainingProgramMaxLength);
            parameters.Add(Params.SafeEnvironment.TrainingCompletedOn, record.TrainingCompletedOn, DbType.Date);
            parameters.Add(Params.SafeEnvironment.RenewalDueOn, record.RenewalDueOn, DbType.Date);
            parameters.Add(Params.Common.Notes, record.Notes, DbType.String, size: StaffTrackingLimits.NotesMaxLength);
            parameters.Add(Params.InstitutionDocument.FileName, record.Copy?.FileName, DbType.String, size: StaffTrackingLimits.FileNameMaxLength);
            parameters.Add(Params.InstitutionDocument.OriginalFileName, record.Copy?.OriginalFileName, DbType.String, size: StaffTrackingLimits.FileNameMaxLength);
            parameters.Add(Params.InstitutionDocument.ContentType, record.Copy?.ContentType, DbType.String, size: StaffTrackingLimits.ContentTypeMaxLength);
            parameters.Add(Params.InstitutionDocument.SizeBytes, record.Copy?.SizeBytes, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SafeEnvironmentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a record.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an existing safe-environment record (a renewal included).
        /// Request Flow: SafeEnvironmentService.UpdateAsync() -> SafeEnvironmentRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: SafeEnvironmentUpdateDTOValidator ran before the action.
        /// Business Logic: A new copy replaces the old one, RemoveFile clears it; UpdatedBy comes from UserContextData.
        /// Repository Interaction: Runs StoredProcedure.SafeEnvironmentManage with ActionId DefaultNumber.Two through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome (1, 0, -7) and the replaced or removed copy.
        /// </remarks>
        /// <param name="record">The record, the fields, a new copy or RemoveFile.</param>
        /// <returns>The outcome and the replaced or removed copy.</returns>
        public async Task<StaffTrackingWriteResult> UpdateAsync(SafeEnvironmentRecordDTO record)
        {
            ArgumentNullException.ThrowIfNull(record);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, record.Id, DbType.Int32);
            parameters.Add(Params.SafeEnvironment.BackgroundCheckOn, record.BackgroundCheckOn, DbType.Date);
            parameters.Add(Params.SafeEnvironment.BackgroundCheckResult, record.BackgroundCheckResult, DbType.Byte);
            parameters.Add(Params.SafeEnvironment.TrainingProgram, record.TrainingProgram, DbType.String, size: StaffTrackingLimits.TrainingProgramMaxLength);
            parameters.Add(Params.SafeEnvironment.TrainingCompletedOn, record.TrainingCompletedOn, DbType.Date);
            parameters.Add(Params.SafeEnvironment.RenewalDueOn, record.RenewalDueOn, DbType.Date);
            parameters.Add(Params.Common.Notes, record.Notes, DbType.String, size: StaffTrackingLimits.NotesMaxLength);
            parameters.Add(Params.InstitutionDocument.FileName, record.Copy?.FileName, DbType.String, size: StaffTrackingLimits.FileNameMaxLength);
            parameters.Add(Params.InstitutionDocument.OriginalFileName, record.Copy?.OriginalFileName, DbType.String, size: StaffTrackingLimits.FileNameMaxLength);
            parameters.Add(Params.InstitutionDocument.ContentType, record.Copy?.ContentType, DbType.String, size: StaffTrackingLimits.ContentTypeMaxLength);
            parameters.Add(Params.InstitutionDocument.SizeBytes, record.Copy?.SizeBytes, DbType.Int32);
            parameters.Add(Params.Common.RemoveFile, record.RemoveFile, DbType.Boolean);
            return await dapperHandler.QueryFirstOrDefaultAsync<StaffTrackingWriteResult>(StoredProcedure.SafeEnvironmentManage, parameters, CommandType.StoredProcedure) ?? new StaffTrackingWriteResult();
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a record and answers its copy.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Safe Environment tab.
        /// Request Flow: SafeEnvironmentService.DeleteAsync() -> SafeEnvironmentRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A record of another institution is not found; UpdatedBy comes from UserContextData.
        /// Repository Interaction: Runs StoredProcedure.SafeEnvironmentManage with ActionId DefaultNumber.Three through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome (1, 0) and the copy to remove.
        /// </remarks>
        /// <param name="id">The record identifier.</param>
        /// <returns>The outcome and the copy to remove.</returns>
        public async Task<StaffTrackingWriteResult> DeleteAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<StaffTrackingWriteResult>(StoredProcedure.SafeEnvironmentManage, parameters, CommandType.StoredProcedure) ?? new StaffTrackingWriteResult();
        }

        #endregion DELETE Methods
    }
}
