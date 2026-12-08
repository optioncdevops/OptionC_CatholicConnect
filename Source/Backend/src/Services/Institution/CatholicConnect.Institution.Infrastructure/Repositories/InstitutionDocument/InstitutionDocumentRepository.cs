namespace CatholicConnect.Institution.Infrastructure.Repositories.InstitutionDocument
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInstitutionDocumentRepository for the Institution microservice (Documents, Institutions phase IN3).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_InstitutionDocument_Manage through IDapperHandler; the institution and the user come from UserContextData (the token), never from the request.
    /// </summary>
    public class InstitutionDocumentRepository(IDapperHandler dapperHandler, UserContextData userContext): IInstitutionDocumentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the institution's documents.
        /// </summary>
        /// <remarks>
        /// Purpose: The Documents list (server-side paging, search, sort and type filter).
        /// Request Flow: InstitutionDocumentService.GetListAsync() -> InstitutionDocumentRepository.GetListAsync() -> SQL Server.
        /// Validation Details: InstitutionDocumentQueryDTOValidator ran before the action.
        /// Business Logic: UserContextData.InstitutionId scopes the list; the query is passed on as given.
        /// Repository Interaction: Runs StoredProcedure.InstitutionDocumentManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync (the page, then the count).
        /// Response Details: The page with the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<InstitutionDocumentResult>> GetListAsync(InstitutionDocumentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.InstitutionDocument.DocumentTypeId, query.DocumentTypeId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionDocumentManage, parameters, async grid => new PagedResult<InstitutionDocumentResult> { Items = [.. await grid.ReadAsync<InstitutionDocumentResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one document of the institution with its notes.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Document page.
        /// Request Flow: InstitutionDocumentService.GetByIdAsync() -> InstitutionDocumentRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A document of another institution is not found.
        /// Repository Interaction: Runs StoredProcedure.InstitutionDocumentManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The document, or null.
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>The document, or null when it is not one of the institution's live documents.</returns>
        public async Task<InstitutionDocumentDetailResult?> GetByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<InstitutionDocumentDetailResult>(StoredProcedure.InstitutionDocumentManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the stored file of one document of the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download action; the stored name comes from the row, never from the request.
        /// Request Flow: InstitutionDocumentService.GetFileAsync() -> InstitutionDocumentRepository.GetFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A document of another institution is not found.
        /// Repository Interaction: Runs StoredProcedure.InstitutionDocumentManage with ActionId DefaultNumber.Six through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored file, or null.
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>The stored name, the client name and the content type, or null.</returns>
        public async Task<InstitutionDocumentFileResult?> GetFileAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<InstitutionDocumentFileResult>(StoredProcedure.InstitutionDocumentManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the active document types.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type select of the upload and edit pages and the type filter of the list.
        /// Request Flow: InstitutionDocumentService.GetTypesAsync() -> InstitutionDocumentRepository.GetTypesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The fixed shared list dbo.InstitutionDocumentType.
        /// Repository Interaction: Runs StoredProcedure.InstitutionDocumentManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryAsync.
        /// Response Details: The types.
        /// </remarks>
        /// <returns>The types.</returns>
        public async Task<List<InstitutionDocumentTypeResult>> GetTypesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<InstitutionDocumentTypeResult>(StoredProcedure.InstitutionDocumentManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the row of an uploaded document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Upload Document page, after the service stored the file.
        /// Request Flow: InstitutionDocumentService.AddAsync() -> InstitutionDocumentRepository.AddAsync() -> SQL Server.
        /// Validation Details: InstitutionDocumentDTOValidator ran before the action; the service checked the file again.
        /// Business Logic: The institution and CreatedBy come from UserContextData.
        /// Repository Interaction: Runs StoredProcedure.InstitutionDocumentManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a refusal (0, -6, -7).
        /// </remarks>
        /// <param name="record">The described fields and the stored file.</param>
        /// <returns>The new identifier, or an InstitutionDocumentOutcome refusal (0 or less).</returns>
        public async Task<int> AddAsync(InstitutionDocumentRecordDTO record)
        {
            ArgumentNullException.ThrowIfNull(record);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.InstitutionDocument.DocumentTypeId, record.DocumentTypeId, DbType.Int32);
            parameters.Add(Params.InstitutionDocument.Title, record.Title, DbType.String, size: InstitutionDocumentLimits.TitleMaxLength);
            parameters.Add(Params.InstitutionDocument.DocumentDate, record.DocumentDate, DbType.Date);
            parameters.Add(Params.InstitutionDocument.ValidTo, record.ValidTo, DbType.Date);
            parameters.Add(Params.Common.Notes, record.Notes, DbType.String, size: InstitutionDocumentLimits.NotesMaxLength);
            parameters.Add(Params.InstitutionDocument.FileName, record.FileName, DbType.String, size: InstitutionDocumentLimits.FileNameMaxLength);
            parameters.Add(Params.InstitutionDocument.OriginalFileName, record.OriginalFileName, DbType.String, size: InstitutionDocumentLimits.FileNameMaxLength);
            parameters.Add(Params.InstitutionDocument.ContentType, record.ContentType, DbType.String, size: InstitutionDocumentLimits.ContentTypeMaxLength);
            parameters.Add(Params.InstitutionDocument.SizeBytes, record.SizeBytes, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.InstitutionDocumentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the described fields of a document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Document page.
        /// Request Flow: InstitutionDocumentService.UpdateAsync() -> InstitutionDocumentRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: InstitutionDocumentUpdateDTOValidator ran before the action.
        /// Business Logic: The file is not replaced; UpdatedBy comes from UserContextData.
        /// Repository Interaction: Runs StoredProcedure.InstitutionDocumentManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a refusal (0, -6, -7).
        /// </remarks>
        /// <param name="input">The document and its fields.</param>
        /// <returns>The InstitutionDocumentOutcome.</returns>
        public async Task<int> UpdateAsync(InstitutionDocumentUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.InstitutionDocument.DocumentTypeId, input.DocumentTypeId, DbType.Int32);
            parameters.Add(Params.InstitutionDocument.Title, input.Title, DbType.String, size: InstitutionDocumentLimits.TitleMaxLength);
            parameters.Add(Params.InstitutionDocument.DocumentDate, input.DocumentDate, DbType.Date);
            parameters.Add(Params.InstitutionDocument.ValidTo, input.ValidTo, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: InstitutionDocumentLimits.NotesMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.InstitutionDocumentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a document and answers its stored file name.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Documents list.
        /// Request Flow: InstitutionDocumentService.DeleteAsync() -> InstitutionDocumentRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A document of another institution is not found; UpdatedBy comes from UserContextData.
        /// Repository Interaction: Runs StoredProcedure.InstitutionDocumentManage with ActionId DefaultNumber.Three through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome (1, 0) and the stored file name.
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>The outcome and the stored file name.</returns>
        public async Task<InstitutionDocumentDeleteResult> DeleteAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<InstitutionDocumentDeleteResult>(StoredProcedure.InstitutionDocumentManage, parameters, CommandType.StoredProcedure) ?? new InstitutionDocumentDeleteResult();
        }

        #endregion DELETE Methods
    }
}
