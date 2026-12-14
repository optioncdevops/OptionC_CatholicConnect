namespace CatholicConnect.Parish.Infrastructure.Repositories.DocumentCenter
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDocumentCenterRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_DocumentCenter_Manage through IDapperHandler with the parish and the user of UserContextData on every action; the procedure applies the
    ///   live rule (published, not deleted, active category, inside the publish and expiry days of the server clock, the token's parish) and answers NULL for
    ///   every detail the staff chose to hide; the languages of the documents of a page come as a second result set and are attached here; only Result DTOs
    ///   leave this layer.
    /// </summary>
    public class DocumentCenterRepository(IDapperHandler dapperHandler, UserContextData userContext): IDocumentCenterRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the active categories with their live document counts and the featured live documents.
        /// </summary>
        /// <remarks>
        /// Purpose: The opening view of the Documents Center.
        /// Request Flow: IDocumentCenterService.GetSummaryAsync() -> IDocumentCenterRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Five result sets in one round trip: the categories, the featured documents (at most four, each with the user's saved flag), their
        /// languages with the file name of a View And Download file (only for the documents that show them), the languages of every live document (the Language
        /// filter), and the user's saved and download counts; each featured document gets its languages, or null.
        /// Repository Interaction: Runs StoredProcedure.DocumentCenterManage with ActionId DefaultNumber.One (summary) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The summary.
        /// </remarks>
        /// <returns>The summary.</returns>
        public async Task<DocumentCenterSummaryResult> GetSummaryAsync()
        {
            var summary = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentCenterManage, NewParameters(DefaultNumber.One), async grid =>
            {
                var result = new DocumentCenterSummaryResult
                {
                    Categories = [.. await grid.ReadAsync<CenterCategoryResult>()],
                    Featured = [.. await grid.ReadAsync<CenterDocumentResult>()]
                };
                var languages = (await grid.ReadAsync<CenterDocumentLanguageResult>()).ToLookup(language => language.DocumentId);
                foreach (var document in result.Featured.Where(document => languages.Contains(document.Id)))
                {
                    document.Languages = [.. languages[document.Id].Select(language => new CenterLanguageResult { Id = language.Id, Name = language.Name, FileName = language.FileName })];
                }

                result.Languages = [.. await grid.ReadAsync<LookupResult>()];
                var counts = await grid.ReadFirstOrDefaultAsync<CenterCountsResult>();
                result.SavedCount = counts?.SavedCount ?? 0;
                result.DownloadCount = counts?.DownloadCount ?? 0;
                return result;
            }, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Reads one page of the live documents of the parish, with the saved flag of the signed-in user, and the office phone when the page is empty.
        /// </summary>
        /// <remarks>
        /// Purpose: The document list of the Documents Center (and its Saved entry).
        /// Request Flow: IDocumentCenterService.GetDocumentsAsync() -> IDocumentCenterRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The filters (category, language, file type, saved only), the search (the title, the shown description or the keywords contain it),
        /// the paging and the sort are passed as given; the page, the languages of its documents, the total count and the office phone (only for an empty page:
        /// the landline of the parish profile, else its mobile) come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.DocumentCenterManage with ActionId DefaultNumber.Two (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A CenterDocumentPageResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page, the total count and, for an empty page, the office phone.</returns>
        public async Task<CenterDocumentPageResult> GetListAsync(CenterDocumentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Two);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.LanguageId, query.LanguageId, DbType.Int32);
            parameters.Add(Params.DocumentCenter.FileType, query.FileType, DbType.AnsiString, size: DocumentLimits.FileTypeMaxLength);
            parameters.Add(Params.DocumentCenter.SavedOnly, query.SavedOnly, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentCenterManage, parameters, async grid =>
            {
                List<CenterDocumentResult> items = [.. await grid.ReadAsync<CenterDocumentResult>()];
                var languages = (await grid.ReadAsync<CenterDocumentLanguageResult>()).ToLookup(language => language.DocumentId);
                foreach (var document in items.Where(document => languages.Contains(document.Id)))
                {
                    document.Languages = [.. languages[document.Id].Select(language => new CenterLanguageResult { Id = language.Id, Name = language.Name, FileName = language.FileName })];
                }

                int total = await grid.ReadSingleAsync<int>();
                return new CenterDocumentPageResult { Items = items, TotalCount = total, PageNumber = query.PageNumber, PageSize = query.PageSize, OfficePhone = await grid.ReadFirstOrDefaultAsync<string?>() };
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the signed-in user's downloads of the last 90 days.
        /// </summary>
        /// <remarks>
        /// Purpose: My Downloads of the Documents Center (BR-10: only the user's own downloads, only the last 90 days).
        /// Request Flow: IDocumentCenterService.GetMyDownloadsAsync() -> IDocumentCenterRepository.GetMyDownloadsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish and UserContextData.UserId (never a user of the request); the search (the title contains it), the paging and the
        /// sort are passed as given; the procedure says per row whether the document can still be downloaded.
        /// Repository Interaction: Runs StoredProcedure.DocumentCenterManage with ActionId DefaultNumber.Seven (my downloads) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MyDownloadResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MyDownloadResult>> GetMyDownloadsAsync(MyDownloadQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Seven);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentCenterManage, parameters, async grid => new PagedResult<MyDownloadResult>
            {
                Items = [.. await grid.ReadAsync<MyDownloadResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the file of a live document for a preview or a download.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve a preview or a download; the browser never receives the stored name or a path.
        /// Request Flow: IDocumentCenterService.PreviewDocumentAsync() or DownloadDocumentAsync() -> IDocumentCenterRepository.GetFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure applies the live rule; a Link document answers -6, a View Only document asked for as a download -7; without a language
        /// the default file is chosen (English when the document has it, else the lowest language).
        /// Repository Interaction: Runs StoredProcedure.DocumentCenterManage with ActionId DefaultNumber.Three (file) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome and the file, or null.
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <param name="languageId">The language of the file, or null for the default file.</param>
        /// <param name="activityType">DocumentLimits.ActivityPreview or DocumentLimits.ActivityDownload.</param>
        /// <returns>The outcome and the file, or null.</returns>
        public async Task<CenterDocumentFileResult?> GetFileAsync(int documentId, int? languageId, byte activityType)
        {
            var parameters = NewParameters(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, documentId, DbType.Int32);
            parameters.Add(Params.Common.LanguageId, languageId, DbType.Int32);
            parameters.Add(Params.Common.ActivityType, activityType, DbType.Byte);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<CenterDocumentFileResult>(StoredProcedure.DocumentCenterManage, parameters, CommandType.StoredProcedure);
            return file;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a preview or a download of a file by the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The view and download counts of the Document Library.
        /// Request Flow: IDocumentCenterService.PreviewDocumentAsync() or DownloadDocumentAsync() -> IDocumentCenterRepository.RecordActivityAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure writes one Parish.DocumentActivity row (UTC time) when the file belongs to a
        /// document of the parish.
        /// Repository Interaction: Runs StoredProcedure.DocumentCenterManage with ActionId DefaultNumber.Four (record) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="file">The file served.</param>
        /// <param name="activityType">DocumentLimits.ActivityPreview or DocumentLimits.ActivityDownload.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentOutcomeResult> RecordActivityAsync(CenterDocumentFileResult file, byte activityType)
        {
            ArgumentNullException.ThrowIfNull(file);
            var parameters = NewParameters(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, file.DocumentId, DbType.Int32);
            parameters.Add(Params.Common.FileId, file.FileId, DbType.Int32);
            parameters.Add(Params.Common.ActivityType, activityType, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<DocumentOutcomeResult>(StoredProcedure.DocumentCenterManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves (stars) a live document of the parish for the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save star of the Documents Center (section 5.4).
        /// Request Flow: IDocumentCenterService.SaveDocumentAsync() -> IDocumentCenterRepository.SaveAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure saves only a live document of the parish and changes nothing when it is
        /// already saved.
        /// Repository Interaction: Runs StoredProcedure.DocumentCenterManage with ActionId DefaultNumber.Five (save) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentOutcomeResult> SaveAsync(int documentId)
        {
            var parameters = NewParameters(DefaultNumber.Five);
            parameters.Add(Params.Common.Id, documentId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DocumentOutcomeResult>(StoredProcedure.DocumentCenterManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the signed-in user's star of a document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save star of the Documents Center, switched off (section 5.4).
        /// Request Flow: IDocumentCenterService.UnsaveDocumentAsync() -> IDocumentCenterRepository.UnsaveAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure deletes the user's row of the document, if any (idempotent).
        /// Repository Interaction: Runs StoredProcedure.DocumentCenterManage with ActionId DefaultNumber.Six (unsave) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1.
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentOutcomeResult> UnsaveAsync(int documentId)
        {
            var parameters = NewParameters(DefaultNumber.Six);
            parameters.Add(Params.Common.Id, documentId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DocumentOutcomeResult>(StoredProcedure.DocumentCenterManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, and the parish and the user of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters NewParameters(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
