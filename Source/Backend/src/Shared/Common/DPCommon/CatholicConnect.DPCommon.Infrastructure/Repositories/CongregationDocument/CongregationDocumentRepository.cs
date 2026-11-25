namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationDocument
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationDocumentRepository for the DPCommon library (the documents of a congregation present in a diocese).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationDocument_Manage through IDapperHandler with the diocese of UserContextData and the type of the calling menu, never values of the
    ///   request; only Result DTOs leave this layer.
    /// </summary>
    public class CongregationDocumentRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationDocumentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the documents of a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Documents tab of the Congregation Details page.
        /// Request Flow: ICongregationDocumentService.GetListAsync() -> ICongregationDocumentRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A presence of another diocese or type gives an empty page; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationDocumentManage with ActionId DefaultNumber.Four (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationDocumentListResult.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and type filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationDocumentListResult>> GetListAsync(CongregationType type, CongregationDocumentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Four, type);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.CongregationDocument.DocumentTypeId, query.DocumentTypeId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationDocumentManage, parameters, async grid => new PagedResult<CongregationDocumentListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationDocumentListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the active document types.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type select of the Upload Document dialog and the type filter of the Documents tab.
        /// Request Flow: ICongregationDocumentService.GetTypeOptionsAsync() -> ICongregationDocumentRepository.GetTypeOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The fixed lookup of script 149 (active rows).
        /// Repository Interaction: Runs StoredProcedure.CongregationDocumentManage with ActionId DefaultNumber.Five (type options) through IDapperHandler.QueryAsync.
        /// Response Details: The document types ordered by id.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The document types.</returns>
        public async Task<IReadOnlyList<CongregationLookupOptionResult>> GetTypeOptionsAsync(CongregationType type)
        {
            var parameters = Scope(DefaultNumber.Five, type);
            return [.. await dapperHandler.QueryAsync<CongregationLookupOptionResult>(StoredProcedure.CongregationDocumentManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads the stored file of one document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download action of the Documents tab; the stored name comes from the row, never from the request.
        /// Request Flow: ICongregationDocumentService.GetFileAsync() -> ICongregationDocumentRepository.GetFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A document of another diocese or type gives no row.
        /// Repository Interaction: Runs StoredProcedure.CongregationDocumentManage with ActionId DefaultNumber.Three (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored file, or null.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The document identifier.</param>
        /// <returns>The stored file, or null.</returns>
        public async Task<CongregationDocumentFileResult?> GetFileAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Three, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<CongregationDocumentFileResult>(StoredProcedure.CongregationDocumentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the row of an uploaded document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Upload Document dialog, after the service saved the file.
        /// Request Flow: ICongregationDocumentService.AddAsync() -> ICongregationDocumentRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a presence of another diocese or type (0), a house of another presence (-5), an inactive type (-6) and dates out of order
        /// (-7); the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationDocumentManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The described fields and the stored file.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        public async Task<int> AddAsync(CongregationType type, CongregationDocumentRecordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One, type);
            parameters.Add(Params.Common.PresenceId, input.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.HouseId, input.HouseId, DbType.Int32);
            parameters.Add(Params.CongregationDocument.DocumentTypeId, input.DocumentTypeId, DbType.Int32);
            parameters.Add(Params.CongregationDocument.Title, input.Title, DbType.String, size: CongregationLimits.DocumentTitleMaxLength);
            parameters.Add(Params.CongregationDocument.DocumentDate, input.DocumentDate, DbType.Date);
            parameters.Add(Params.CongregationDocument.ValidTo, input.ValidTo, DbType.Date);
            parameters.Add(Params.CongregationDocument.FileName, input.FileName, DbType.String, size: CongregationLimits.DocumentFileNameMaxLength);
            parameters.Add(Params.CongregationDocument.OriginalFileName, input.OriginalFileName, DbType.String, size: CongregationLimits.DocumentFileNameMaxLength);
            parameters.Add(Params.CongregationDocument.ContentType, input.ContentType, DbType.String, size: CongregationLimits.ContentTypeMaxLength);
            parameters.Add(Params.CongregationDocument.SizeBytes, input.SizeBytes, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationDocumentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Documents tab.
        /// Request Flow: ICongregationDocumentService.DeleteAsync() -> ICongregationDocumentRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A document of another diocese or type is not found (0); the stored file name is returned so the service removes the file.
        /// Repository Interaction: Runs StoredProcedure.CongregationDocumentManage with ActionId DefaultNumber.Two (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome and the stored file name.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The document identifier.</param>
        /// <returns>The outcome and the stored file name.</returns>
        public async Task<CongregationDocumentDeleteResult> DeleteAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Two, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<CongregationDocumentDeleteResult>(StoredProcedure.CongregationDocumentManage, parameters, CommandType.StoredProcedure);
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

        #endregion Helpers
    }
}
