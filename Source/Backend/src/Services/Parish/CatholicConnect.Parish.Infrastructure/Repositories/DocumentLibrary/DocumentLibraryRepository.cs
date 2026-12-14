namespace CatholicConnect.Parish.Infrastructure.Repositories.DocumentLibrary
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDocumentLibraryRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_DocumentCategory_Manage and Parish.usp_Document_Manage through IDapperHandler with the parish and the user of UserContextData on every
    ///   action (the procedures scope every row to the parish and stamp the audit columns with the user); the file names come from the service, which checked
    ///   and stored the files; only Result DTOs leave this layer.
    /// </summary>
    public class DocumentLibraryRepository(IDapperHandler dapperHandler, UserContextData userContext): IDocumentLibraryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the document categories of the parish with their document counts.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Categories grid of the Document Library.
        /// Request Flow: IDocumentLibraryService.GetCategoriesAsync() -> IDocumentLibraryRepository.GetCategoryListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The procedure first adds the six default categories when the parish has none; the active filter, the search (the name contains it),
        /// the paging and the sort are passed as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.DocumentCategoryManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DocumentCategoryResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional active filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<DocumentCategoryResult>> GetCategoryListAsync(DocumentCategoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Five);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentCategoryManage, parameters, async grid => new PagedResult<DocumentCategoryResult>
            {
                Items = [.. await grid.ReadAsync<DocumentCategoryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one live document category of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the category edit form.
        /// Request Flow: IDocumentLibraryService.GetCategoryAsync() -> IDocumentLibraryRepository.GetCategoryByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A category of another parish or a deleted one has no row.
        /// Repository Interaction: Runs StoredProcedure.DocumentCategoryManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The category, or null.
        /// </remarks>
        /// <param name="id">The category identifier.</param>
        /// <returns>The category, or null.</returns>
        public async Task<DocumentCategoryResult?> GetCategoryByIdAsync(int id)
        {
            var parameters = NewParameters(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var category = await dapperHandler.QueryFirstOrDefaultAsync<DocumentCategoryResult>(StoredProcedure.DocumentCategoryManage, parameters, CommandType.StoredProcedure);
            return category;
        }

        /// <summary>
        /// Reads the lists of the document form: the active categories, the active languages, the access modes and the statuses.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Category, Language, Access Mode and Status selects of the form and the filters of the grid.
        /// Request Flow: IDocumentLibraryService.GetOptionsAsync() -> IDocumentLibraryRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Six short lists, unpaged (DC3 adds the audiences and the form field types); the procedure adds the six default categories when the
        /// parish has none.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The six lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<DocumentLibraryOptionsResult> GetOptionsAsync()
        {
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentManage, NewParameters(DefaultNumber.Six), async grid => new DocumentLibraryOptionsResult
            {
                Categories = [.. await grid.ReadAsync<LookupResult>()],
                Languages = [.. await grid.ReadAsync<LookupResult>()],
                AccessModes = [.. await grid.ReadAsync<LookupResult>()],
                Statuses = [.. await grid.ReadAsync<LookupResult>()],
                Audiences = [.. await grid.ReadAsync<LookupResult>()],
                FormFieldTypes = [.. await grid.ReadAsync<LookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads one page of the documents of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Documents grid of the Document Library.
        /// Request Flow: IDocumentLibraryService.GetDocumentsAsync() -> IDocumentLibraryRepository.GetDocumentListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Every live document of the parish (drafts included); the filters, the search (the title, description or keywords contain it), the
        /// paging and the sort are passed as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DocumentListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<DocumentListResult>> GetDocumentListAsync(DocumentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Five);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.DocumentLibrary.AccessMode, query.AccessMode, DbType.Byte);
            parameters.Add(Params.DocumentLibrary.IsFeatured, query.IsFeatured, DbType.Boolean);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentManage, parameters, async grid => new PagedResult<DocumentListResult>
            {
                Items = [.. await grid.ReadAsync<DocumentListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one live document of the parish with its current files and counts.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the document edit form and its file list.
        /// Request Flow: IDocumentLibraryService.GetDocumentAsync() -> IDocumentLibraryRepository.GetDocumentByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A document of another parish or a deleted one has no result set.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync (the
        /// document, its current files, the audience families and the field maps of the current files, phase DC3).
        /// Response Details: The document with its files, families and field maps, or null.
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>The document, or null.</returns>
        public async Task<DocumentResult?> GetDocumentByIdAsync(int id)
        {
            var parameters = NewParameters(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var document = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<DocumentResult>();
                row?.Files = [.. await grid.ReadAsync<DocumentFileResult>()];
                row?.Families = [.. await grid.ReadAsync<DocumentFamilyResult>()];
                row?.FieldMaps = [.. await grid.ReadAsync<DocumentFieldMapResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return document;
        }

        /// <summary>
        /// Reads the stored file of one file row (current or replaced) of a live document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the staff preview of a file; the browser never receives the stored name or a path.
        /// Request Flow: IDocumentLibraryService.GetDocumentFileAsync() -> IDocumentLibraryRepository.GetDocumentFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A file of another document, of a document of another parish or of a deleted document has no row.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Nine (stored file) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored file, or null.
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The file row.</param>
        /// <returns>The stored file, or null.</returns>
        public async Task<DocumentStoredFileResult?> GetDocumentFileAsync(int documentId, int fileId)
        {
            var parameters = NewParameters(DefaultNumber.Nine);
            parameters.Add(Params.Common.Id, documentId, DbType.Int32);
            parameters.Add(Params.Common.FileId, fileId, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<DocumentStoredFileResult>(StoredProcedure.DocumentManage, parameters, CommandType.StoredProcedure);
            return file;
        }

        /// <summary>
        /// Reads one page of who previewed or downloaded a live document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Activity panel of a document in the Document Library.
        /// Request Flow: IDocumentLibraryService.GetDocumentActivityAsync() -> IDocumentLibraryRepository.GetActivityListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The procedure returns no result set when the document is not a live document of the parish; otherwise one page and the total count.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Ten (activity) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DocumentActivityResult, or null.
        /// </remarks>
        /// <param name="query">The document, the activity filter and the paging, search and sort values.</param>
        /// <returns>The page and the total count, or null.</returns>
        public async Task<PagedResult<DocumentActivityResult>?> GetActivityListAsync(DocumentActivityQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Ten);
            parameters.Add(Params.Common.Id, query.DocumentId, DbType.Int32);
            parameters.Add(Params.Common.ActivityType, query.ActivityType, DbType.Byte);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                return new PagedResult<DocumentActivityResult>
                {
                    Items = [.. await grid.ReadAsync<DocumentActivityResult>()],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize
                };
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the portal pages a Link document may open.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the portal page list of the document form, so a Link document opens a page every parishioner can open.
        /// Request Flow: IDocumentLibraryService.GetPortalPagesAsync() -> IDocumentLibraryRepository.GetPortalPagesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active menu pages with a route on which the Member role of the parish has Read or Read and Write (the parish row, else the
        /// default row); a bounded list returned whole, by title.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Eleven (portal pages) through IDapperHandler.QueryAsync.
        /// Response Details: A list of DocumentPortalPageResult.
        /// </remarks>
        /// <returns>The pages.</returns>
        public async Task<List<DocumentPortalPageResult>> GetPortalPagesAsync()
        {
            var pages = await dapperHandler.QueryAsync<DocumentPortalPageResult>(StoredProcedure.DocumentManage, NewParameters(DefaultNumber.Eleven), CommandType.StoredProcedure);
            return [.. pages];
        }

        /// <summary>
        /// Reads one page of the activity report of a period.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Activity report of the Document Library.
        /// Request Flow: IDocumentLibraryService.GetActivityReportAsync() -> IDocumentLibraryRepository.GetActivityReportAsync() -> SQL Server.
        /// Validation Details: None; the query DTO (the period is required and at most ReportMaxDays long) was validated before the action ran.
        /// Business Logic: Per live document of the parish the previews, downloads and distinct users between the two days (both included); the category
        /// filter, the search (the title contains it), the paging and the sort are passed as given.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Twelve (activity report) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DocumentActivityReportResult.
        /// </remarks>
        /// <param name="query">The period, the category and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<DocumentActivityReportResult>> GetActivityReportAsync(DocumentActivityReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Twelve);
            parameters.Add(Params.Common.StartDate, query.StartDate, DbType.Date);
            parameters.Add(Params.Common.EndDate, query.EndDate, DbType.Date);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentManage, parameters, async grid => new PagedResult<DocumentActivityReportResult>
            {
                Items = [.. await grid.ReadAsync<DocumentActivityReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the published documents of the parish that expire in the next 30 days.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Expiring Soon report of the Document Library.
        /// Request Flow: IDocumentLibraryService.GetExpiringDocumentsAsync() -> IDocumentLibraryRepository.GetExpiringAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Published, not deleted documents whose expiry day is between today and today + 30 days; the category filter, the search, the paging
        /// and the sort are passed as given.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Thirteen (expiring) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ExpiringDocumentResult.
        /// </remarks>
        /// <param name="query">The category and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ExpiringDocumentResult>> GetExpiringAsync(ExpiringDocumentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Thirteen);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentManage, parameters, async grid => new PagedResult<ExpiringDocumentResult>
            {
                Items = [.. await grid.ReadAsync<ExpiringDocumentResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the live, active families of the parish for the audience picker (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The family picker of a Selected Families document.
        /// Request Flow: IDocumentLibraryService.GetFamiliesAsync() -> IDocumentLibraryRepository.GetFamiliesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The search (the family code or name contains it) and the paging are passed as given; always by family name; the page and the total
        /// count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Fourteen through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DocumentFamilyPickResult.
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<DocumentFamilyPickResult>> GetFamiliesAsync(DocumentFamilyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Fourteen);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentManage, parameters, async grid => new PagedResult<DocumentFamilyPickResult>
            {
                Items = [.. await grid.ReadAsync<DocumentFamilyPickResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a document category to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the category add form.
        /// Request Flow: IDocumentLibraryService.AddCategoryAsync() -> IDocumentLibraryRepository.AddCategoryAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (CreatedBy); the procedure checks that the name is free in the parish.
        /// Repository Interaction: Runs StoredProcedure.DocumentCategoryManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, 0 or -99.
        /// </remarks>
        /// <param name="input">The category form.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentOutcomeResult> AddCategoryAsync(DocumentCategoryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.One);
            AddCategoryParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<DocumentOutcomeResult>(StoredProcedure.DocumentCategoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Adds a document to the parish with its first stored file (none for a Link document).
        /// </summary>
        /// <remarks>
        /// Purpose: Save the document add form, after the service checked and stored the file.
        /// Request Flow: IDocumentLibraryService.AddDocumentAsync() -> IDocumentLibraryRepository.AddDocumentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (CreatedBy) and the status; the procedure checks the category, the language, the files
        /// against the access mode, the title in the parish and the featured limit, and writes the document and its file in one transaction.
        /// When the form asks for it and the document is inserted Published and live today, the procedure also notifies every parishioner (but the publisher)
        /// in the same transaction.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a DocumentSaveStatus, and the number of parishioners notified.
        /// </remarks>
        /// <param name="input">The document form.</param>
        /// <param name="file">The stored file, or null.</param>
        /// <param name="notifyTitle">The title of the publish notification.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentPublishOutcomeResult> AddDocumentAsync(DocumentDTO input, DocumentFileSaveDTO? file, string notifyTitle)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.One);
            AddDocumentParameters(parameters, input, file);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.DocumentLibrary.NotifyParishioners, input.NotifyParishioners, DbType.Boolean);
            parameters.Add(Params.DocumentLibrary.NotifyTitle, notifyTitle, DbType.String, size: DocumentLimits.NotificationTitleMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<DocumentPublishOutcomeResult>(StoredProcedure.DocumentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sends the due-date reminders of one batch of documents of every parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The run of the DocumentReminderWorker background job.
        /// Request Flow: DocumentReminderWorker -> IDocumentLibraryService.SendDueRemindersAsync() -> IDocumentLibraryRepository.SendDueRemindersAsync() -> SQL Server.
        /// Validation Details: The values come from the typed DocumentReminder settings.
        /// Business Logic: No user and no parish: the procedure reads the live, published documents with RemindDue whose due date (TagDate) is between today
        /// and today + daysBefore and that were not yet reminded for that date, writes one notification per parishioner of the document's parish and stamps
        /// the document, in one transaction.
        /// Repository Interaction: Runs StoredProcedure.DocumentReminderSend (no ActionId) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The documents reminded and the notifications written.
        /// </remarks>
        /// <param name="daysBefore">The days before the due date.</param>
        /// <param name="batchSize">The most documents of the call.</param>
        /// <param name="title">The title of the notification.</param>
        /// <returns>The counts.</returns>
        public async Task<DocumentReminderResult> SendDueRemindersAsync(int daysBefore, int batchSize, string title)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.DocumentReminder.DaysBefore, daysBefore, DbType.Int32);
            parameters.Add(Params.DocumentReminder.BatchSize, batchSize, DbType.Int32);
            parameters.Add(Params.Common.Title, title, DbType.String, size: DocumentLimits.NotificationTitleMaxLength);
            var result = await dapperHandler.QuerySingleAsync<DocumentReminderResult>(StoredProcedure.DocumentReminderSend, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a document category of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the category edit form.
        /// Request Flow: IDocumentLibraryService.UpdateCategoryAsync() -> IDocumentLibraryRepository.UpdateCategoryAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (UpdatedBy); the procedure checks the row and that the name is free in the parish.
        /// Repository Interaction: Runs StoredProcedure.DocumentCategoryManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, 0 or -99.
        /// </remarks>
        /// <param name="input">The category form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentOutcomeResult> UpdateCategoryAsync(DocumentCategoryUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddCategoryParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<DocumentOutcomeResult>(StoredProcedure.DocumentCategoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Updates a document of the parish, and adds or replaces the file of one language when a stored file is sent.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the document edit form, after the service checked and stored a new file.
        /// Request Flow: IDocumentLibraryService.UpdateDocumentAsync() -> IDocumentLibraryRepository.UpdateDocumentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (UpdatedBy); without a new file the file parameters are NULL and the files are kept; with
        /// one, the current file of its language becomes history and the new one current; a switch to Link retires every current file; all in one transaction.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a DocumentSaveStatus.
        /// </remarks>
        /// <param name="input">The document form with the identifier.</param>
        /// <param name="file">The new stored file, or null.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentOutcomeResult> UpdateDocumentAsync(DocumentUpdateDTO input, DocumentFileSaveDTO? file)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddDocumentParameters(parameters, input, file);
            var outcome = await dapperHandler.QuerySingleAsync<DocumentOutcomeResult>(StoredProcedure.DocumentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Publishes or unpublishes a document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Publish and Unpublish actions of the grid.
        /// Request Flow: IDocumentLibraryService.SetDocumentStatusAsync() -> IDocumentLibraryRepository.SetStatusAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (UpdatedBy); the procedure checks the featured limit when a featured document is published.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Eight (set status) through IDapperHandler.QuerySingleAsync.
        /// When a draft becomes published, the document is live today and the request asks for it, the procedure also notifies every parishioner (but the
        /// publisher) once, in the same transaction.
        /// Response Details: The outcome row: 1, 0 or -5, and the number of parishioners notified.
        /// </remarks>
        /// <param name="input">The document, the new status and the notify flag.</param>
        /// <param name="notifyTitle">The title of the publish notification.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentPublishOutcomeResult> SetStatusAsync(DocumentStatusDTO input, string notifyTitle)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.Eight);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.DocumentLibrary.NotifyParishioners, input.NotifyParishioners, DbType.Boolean);
            parameters.Add(Params.DocumentLibrary.NotifyTitle, notifyTitle, DbType.String, size: DocumentLimits.NotificationTitleMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<DocumentPublishOutcomeResult>(StoredProcedure.DocumentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Replaces the field map of one current PDF file of a personalised document of the parish (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the field map editor.
        /// Request Flow: IDocumentLibraryService.SaveFieldMapAsync() -> IDocumentLibraryRepository.SaveFieldMapAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the service checked the field names against the PDF.
        /// Business Logic: Passes the parish and UserContextData.UserId (CreatedBy of the rows, UpdatedBy of the document) and the rows as a table-valued
        /// parameter; the procedure replaces the whole map of the file in one transaction.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Fifteen through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, 0 or -10.
        /// </remarks>
        /// <param name="input">The document, the file and the rows.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentOutcomeResult> SaveFieldMapAsync(DocumentFieldMapDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.Fifteen);
            parameters.Add(Params.Common.Id, input.DocumentId, DbType.Int32);
            parameters.Add(Params.Common.FileId, input.FileId, DbType.Int32);
            parameters.Add(Params.DocumentLibrary.FieldMap, ToFieldMapTable(input.Fields).AsTableValuedParameter(StoredProcedure.DocumentFieldMapType));
            var outcome = await dapperHandler.QuerySingleAsync<DocumentOutcomeResult>(StoredProcedure.DocumentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a document category of the parish that holds no document.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Categories grid.
        /// Request Flow: IDocumentLibraryService.DeleteCategoryAsync() -> IDocumentLibraryRepository.DeleteCategoryAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (UpdatedBy); a category that still holds documents is refused (it can be deactivated).
        /// Repository Interaction: Runs StoredProcedure.DocumentCategoryManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, 0 or -4.
        /// </remarks>
        /// <param name="id">The category identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentOutcomeResult> DeleteCategoryAsync(int id)
        {
            var parameters = NewParameters(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DocumentOutcomeResult>(StoredProcedure.DocumentCategoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Deletes (soft delete) a document of the parish; its files are kept.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Documents grid.
        /// Request Flow: IDocumentLibraryService.DeleteDocumentAsync() -> IDocumentLibraryRepository.DeleteDocumentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (UpdatedBy); the file rows and the stored files stay with the deleted row.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentOutcomeResult> DeleteDocumentAsync(int id)
        {
            var parameters = NewParameters(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DocumentOutcomeResult>(StoredProcedure.DocumentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Removes the current file of one language of a document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a file of the document form.
        /// Request Flow: IDocumentLibraryService.RemoveDocumentFileAsync() -> IDocumentLibraryRepository.RemoveFileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (UpdatedBy of the document); the row becomes history (IsCurrent 0) and the stored file is
        /// kept; the only file of a View Only or View And Download document is refused.
        /// Repository Interaction: Runs StoredProcedure.DocumentManage with ActionId DefaultNumber.Seven (remove file) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, 0 or -7.
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The current file row.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentOutcomeResult> RemoveFileAsync(int documentId, int fileId)
        {
            var parameters = NewParameters(DefaultNumber.Seven);
            parameters.Add(Params.Common.Id, documentId, DbType.Int32);
            parameters.Add(Params.Common.FileId, fileId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DocumentOutcomeResult>(StoredProcedure.DocumentManage, parameters, CommandType.StoredProcedure);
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

        /// <summary>
        /// Adds the paging, search and sort values of a list query as given.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="query">The list query.</param>
        public static void AddPaging(DynamicParameters parameters, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(query);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
        }

        /// <summary>
        /// Adds the columns a category add and update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The category form.</param>
        public static void AddCategoryParameters(DynamicParameters parameters, DocumentCategoryDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: DocumentLimits.CategoryNameMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: DocumentLimits.CategoryDescriptionMaxLength);
            parameters.Add(Params.Common.SortOrder, input.SortOrder, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
        }

        /// <summary>
        /// Adds the columns a document add and update share (DC3: the audience with its families and the personalised flag), and the stored file when one was sent.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The document form.</param>
        /// <param name="file">The stored file, or null.</param>
        public static void AddDocumentParameters(DynamicParameters parameters, DocumentBaseDTO input, DocumentFileSaveDTO? file)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: DocumentLimits.TitleMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: DocumentLimits.DescriptionMaxLength);
            parameters.Add(Params.DocumentLibrary.AccessMode, input.AccessMode, DbType.Byte);
            parameters.Add(Params.DocumentLibrary.LinkUrl, input.LinkUrl, DbType.String, size: DocumentLimits.LinkUrlMaxLength);
            parameters.Add(Params.DocumentLibrary.Keywords, input.Keywords, DbType.String, size: DocumentLimits.KeywordsMaxLength);
            parameters.Add(Params.DocumentLibrary.TagText, input.TagText, DbType.String, size: DocumentLimits.TagTextMaxLength);
            parameters.Add(Params.DocumentLibrary.TagDate, input.TagDate, DbType.Date);
            parameters.Add(Params.DocumentLibrary.IsFeatured, input.IsFeatured, DbType.Boolean);
            parameters.Add(Params.DocumentLibrary.PublishFrom, input.PublishFrom, DbType.Date);
            parameters.Add(Params.DocumentLibrary.ExpireOn, input.ExpireOn, DbType.Date);
            parameters.Add(Params.DocumentLibrary.ShowDescription, input.ShowDescription, DbType.Boolean);
            parameters.Add(Params.DocumentLibrary.ShowFileType, input.ShowFileType, DbType.Boolean);
            parameters.Add(Params.DocumentLibrary.ShowFileSize, input.ShowFileSize, DbType.Boolean);
            parameters.Add(Params.DocumentLibrary.ShowUpdatedDate, input.ShowUpdatedDate, DbType.Boolean);
            parameters.Add(Params.DocumentLibrary.ShowLanguage, input.ShowLanguage, DbType.Boolean);
            parameters.Add(Params.DocumentLibrary.ShowUploadedBy, input.ShowUploadedBy, DbType.Boolean);
            parameters.Add(Params.DocumentLibrary.ShowTag, input.ShowTag, DbType.Boolean);
            parameters.Add(Params.DocumentLibrary.RemindDue, input.RemindDue, DbType.Boolean);
            parameters.Add(Params.DocumentLibrary.Audience, input.Audience, DbType.Byte);
            parameters.Add(Params.DocumentLibrary.AudienceFamilyIds, ToIdTable(input.Audience == DocumentLimits.AudienceSelectedFamilies ? input.FamilyIds : []).AsTableValuedParameter(StoredProcedure.IdType));
            parameters.Add(Params.DocumentLibrary.IsPersonalised, input.IsPersonalised, DbType.Boolean);
            if (file is not null)
            {
                parameters.Add(Params.Common.LanguageId, file.LanguageId, DbType.Int32);
                parameters.Add(Params.DocumentLibrary.OriginalFileName, file.OriginalFileName, DbType.String, size: DocumentLimits.OriginalFileNameMaxLength);
                parameters.Add(Params.DocumentLibrary.StoredFileName, file.StoredFileName, DbType.String, size: DocumentLimits.StoredFileNameMaxLength);
                parameters.Add(Params.DocumentLibrary.FileExtension, file.FileExtension, DbType.AnsiString, size: DocumentLimits.FileExtensionMaxLength);
                parameters.Add(Params.DocumentLibrary.ContentType, file.ContentType, DbType.AnsiString, size: DocumentLimits.ContentTypeMaxLength);
                parameters.Add(Params.DocumentLibrary.SizeBytes, file.SizeBytes, DbType.Int32);
            }
        }

        /// <summary>
        /// Builds the identifier table of the audience families (each family once).
        /// </summary>
        /// <param name="ids">The family identifiers.</param>
        /// <returns>The table to pass as StoredProcedure.IdType.</returns>
        public static DataTable ToIdTable(IEnumerable<int> ids)
        {
            ArgumentNullException.ThrowIfNull(ids);
            var table = new DataTable();
            table.Columns.Add(nameof(LookupResult.Id), typeof(int));
            foreach (int id in ids.Distinct())
            {
                table.Rows.Add(id);
            }

            return table;
        }

        /// <summary>
        /// Builds the field map table of a save (each field name once; the last row of a name wins).
        /// </summary>
        /// <param name="rows">The field map rows.</param>
        /// <returns>The table to pass as StoredProcedure.DocumentFieldMapType.</returns>
        public static DataTable ToFieldMapTable(IEnumerable<DocumentFieldMapRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var table = new DataTable();
            table.Columns.Add(nameof(DocumentFieldMapRowDTO.FieldName), typeof(string));
            table.Columns.Add(nameof(DocumentFieldMapRowDTO.DataKey), typeof(string));
            foreach (var row in rows.GroupBy(row => row.FieldName, StringComparer.Ordinal).Select(group => group.Last()))
            {
                table.Rows.Add(row.FieldName, row.DataKey);
            }

            return table;
        }

        #endregion Helpers
    }
}
