namespace CatholicConnect.Institution.Infrastructure.Repositories.StaffCredential
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStaffCredentialRepository for the Institution microservice (Licences And Certifications, Institutions phase IN5).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_StaffCredential_Manage through IDapperHandler; the institution and the user come from UserContextData (the token), never from the request.
    /// </summary>
    public class StaffCredentialRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffCredentialRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of a person's licences and certifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The lists of the Licences And Certifications and Catechist Certification tabs.
        /// Request Flow: StaffCredentialService.GetListAsync() -> StaffCredentialRepository.GetListAsync() -> SQL Server.
        /// Validation Details: StaffCredentialQueryDTOValidator ran before the action.
        /// Business Logic: UserContextData.InstitutionId scopes the person; the query is passed on as given.
        /// Repository Interaction: Runs StoredProcedure.StaffCredentialManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync (the page, then the count).
        /// Response Details: The page with the total count.
        /// </remarks>
        /// <param name="query">The person's staff row, the kind, paging, search and sort.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<StaffCredentialResult>> GetListAsync(StaffCredentialQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.StaffAccess.StaffId, query.StaffId, DbType.Int32);
            parameters.Add(Params.StaffCredential.CredentialKind, query.CredentialKind, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffCredentialManage, parameters, async grid => new PagedResult<StaffCredentialResult> { Items = [.. await grid.ReadAsync<StaffCredentialResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one record with its notes.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of a licence or certification.
        /// Request Flow: StaffCredentialService.GetByIdAsync() -> StaffCredentialRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A record of another institution is not found.
        /// Repository Interaction: Runs StoredProcedure.StaffCredentialManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The record, or null.
        /// </remarks>
        /// <param name="id">The record identifier.</param>
        /// <returns>The record, or null.</returns>
        public async Task<StaffCredentialDetailResult?> GetByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<StaffCredentialDetailResult>(StoredProcedure.StaffCredentialManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the active types of a kind and Other, or every active type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type select of the dialogs.
        /// Request Flow: StaffCredentialService.GetTypesAsync() -> StaffCredentialRepository.GetTypesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The fixed list Institution.CredentialType (737).
        /// Repository Interaction: Runs StoredProcedure.StaffCredentialManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryAsync.
        /// Response Details: The types.
        /// </remarks>
        /// <param name="credentialKind">The kind, or null.</param>
        /// <returns>The types.</returns>
        public async Task<List<CredentialTypeResult>> GetTypesAsync(byte? credentialKind)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.StaffCredential.CredentialKind, credentialKind, DbType.Byte);
            return [.. await dapperHandler.QueryAsync<CredentialTypeResult>(StoredProcedure.StaffCredentialManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads the stored copy of a record.
        /// </summary>
        /// <remarks>
        /// Purpose: The download of the copy; the stored name comes from the row, never from the request.
        /// Request Flow: StaffCredentialService.GetFileAsync() -> StaffCredentialRepository.GetFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A record of another institution, or without a copy, is not found.
        /// Repository Interaction: Runs StoredProcedure.StaffCredentialManage with ActionId DefaultNumber.Six through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored copy, or null.
        /// </remarks>
        /// <param name="id">The record identifier.</param>
        /// <returns>The stored copy, or null.</returns>
        public async Task<StaffTrackingFileResult?> GetFileAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<StaffTrackingFileResult>(StoredProcedure.StaffCredentialManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a record.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of a new licence or certification, after the service stored the copy.
        /// Request Flow: StaffCredentialService.AddAsync() -> StaffCredentialRepository.AddAsync() -> SQL Server.
        /// Validation Details: StaffCredentialDTOValidator ran before the action.
        /// Business Logic: The institution and CreatedBy come from UserContextData.
        /// Repository Interaction: Runs StoredProcedure.StaffCredentialManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a refusal (0, -6, -7).
        /// </remarks>
        /// <param name="record">The staff row, the kind, the fields and the stored copy.</param>
        /// <returns>The new identifier, or a StaffTrackingOutcome refusal.</returns>
        public async Task<int> AddAsync(StaffCredentialRecordDTO record)
        {
            ArgumentNullException.ThrowIfNull(record);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.StaffAccess.StaffId, record.StaffId, DbType.Int32);
            parameters.Add(Params.StaffCredential.CredentialKind, record.CredentialKind, DbType.Byte);
            parameters.Add(Params.StaffCredential.CredentialTypeId, record.CredentialTypeId, DbType.Int32);
            parameters.Add(Params.StaffCredential.Number, record.Number, DbType.String, size: StaffTrackingLimits.NumberMaxLength);
            parameters.Add(Params.StaffCredential.IssuedBy, record.IssuedBy, DbType.String, size: StaffTrackingLimits.IssuedByMaxLength);
            parameters.Add(Params.StaffCredential.Level, record.Level, DbType.String, size: StaffTrackingLimits.LevelMaxLength);
            parameters.Add(Params.StaffCredential.Hours, record.Hours, DbType.Decimal, precision: StaffTrackingLimits.HoursPrecision, scale: StaffTrackingLimits.HoursScale);
            parameters.Add(Params.StaffCredential.IssuedOn, record.IssuedOn, DbType.Date);
            parameters.Add(Params.StaffCredential.ExpiresOn, record.ExpiresOn, DbType.Date);
            parameters.Add(Params.Common.Notes, record.Notes, DbType.String, size: StaffTrackingLimits.NotesMaxLength);
            parameters.Add(Params.InstitutionDocument.FileName, record.Copy?.FileName, DbType.String, size: StaffTrackingLimits.FileNameMaxLength);
            parameters.Add(Params.InstitutionDocument.OriginalFileName, record.Copy?.OriginalFileName, DbType.String, size: StaffTrackingLimits.FileNameMaxLength);
            parameters.Add(Params.InstitutionDocument.ContentType, record.Copy?.ContentType, DbType.String, size: StaffTrackingLimits.ContentTypeMaxLength);
            parameters.Add(Params.InstitutionDocument.SizeBytes, record.Copy?.SizeBytes, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffCredentialManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a record.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an existing licence or certification (a renewal included).
        /// Request Flow: StaffCredentialService.UpdateAsync() -> StaffCredentialRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: StaffCredentialUpdateDTOValidator ran before the action.
        /// Business Logic: The kind is kept; a new copy replaces the old one, RemoveFile clears it; UpdatedBy comes from UserContextData.
        /// Repository Interaction: Runs StoredProcedure.StaffCredentialManage with ActionId DefaultNumber.Two through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome (1, 0, -6, -7) and the replaced or removed copy.
        /// </remarks>
        /// <param name="record">The record, the fields, a new copy or RemoveFile.</param>
        /// <returns>The outcome and the replaced or removed copy.</returns>
        public async Task<StaffTrackingWriteResult> UpdateAsync(StaffCredentialRecordDTO record)
        {
            ArgumentNullException.ThrowIfNull(record);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, record.Id, DbType.Int32);
            parameters.Add(Params.StaffCredential.CredentialTypeId, record.CredentialTypeId, DbType.Int32);
            parameters.Add(Params.StaffCredential.Number, record.Number, DbType.String, size: StaffTrackingLimits.NumberMaxLength);
            parameters.Add(Params.StaffCredential.IssuedBy, record.IssuedBy, DbType.String, size: StaffTrackingLimits.IssuedByMaxLength);
            parameters.Add(Params.StaffCredential.Level, record.Level, DbType.String, size: StaffTrackingLimits.LevelMaxLength);
            parameters.Add(Params.StaffCredential.Hours, record.Hours, DbType.Decimal, precision: StaffTrackingLimits.HoursPrecision, scale: StaffTrackingLimits.HoursScale);
            parameters.Add(Params.StaffCredential.IssuedOn, record.IssuedOn, DbType.Date);
            parameters.Add(Params.StaffCredential.ExpiresOn, record.ExpiresOn, DbType.Date);
            parameters.Add(Params.Common.Notes, record.Notes, DbType.String, size: StaffTrackingLimits.NotesMaxLength);
            parameters.Add(Params.InstitutionDocument.FileName, record.Copy?.FileName, DbType.String, size: StaffTrackingLimits.FileNameMaxLength);
            parameters.Add(Params.InstitutionDocument.OriginalFileName, record.Copy?.OriginalFileName, DbType.String, size: StaffTrackingLimits.FileNameMaxLength);
            parameters.Add(Params.InstitutionDocument.ContentType, record.Copy?.ContentType, DbType.String, size: StaffTrackingLimits.ContentTypeMaxLength);
            parameters.Add(Params.InstitutionDocument.SizeBytes, record.Copy?.SizeBytes, DbType.Int32);
            parameters.Add(Params.Common.RemoveFile, record.RemoveFile, DbType.Boolean);
            return await dapperHandler.QueryFirstOrDefaultAsync<StaffTrackingWriteResult>(StoredProcedure.StaffCredentialManage, parameters, CommandType.StoredProcedure) ?? new StaffTrackingWriteResult();
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a record and answers its copy.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the tabs.
        /// Request Flow: StaffCredentialService.DeleteAsync() -> StaffCredentialRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A record of another institution is not found; UpdatedBy comes from UserContextData.
        /// Repository Interaction: Runs StoredProcedure.StaffCredentialManage with ActionId DefaultNumber.Three through IDapperHandler.QueryFirstOrDefaultAsync.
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
            return await dapperHandler.QueryFirstOrDefaultAsync<StaffTrackingWriteResult>(StoredProcedure.StaffCredentialManage, parameters, CommandType.StoredProcedure) ?? new StaffTrackingWriteResult();
        }

        #endregion DELETE Methods
    }
}
