namespace CatholicConnect.Parish.Infrastructure.Repositories.DocumentForm
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDocumentFormRepository for the Parish microservice (phase DC3).
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_DocumentForm_Manage through IDapperHandler with the parish and the user of UserContextData on every action (the procedure scopes
    ///   every row to the parish and stamps the audit columns with the user); the options of a choice field are stored as a JSON array built here; only
    ///   Result DTOs leave this layer.
    /// </summary>
    public class DocumentFormRepository(IDapperHandler dapperHandler, UserContextData userContext): IDocumentFormRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an Online Form document of the parish with every field.
        /// </summary>
        /// <remarks>
        /// Purpose: The form editor of the Document Library.
        /// Request Flow: IDocumentFormService.GetFormAsync() -> IDocumentFormRepository.GetFormAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A document of another parish, a deleted one or one that is not an Online Form has no result set.
        /// Repository Interaction: Runs StoredProcedure.DocumentFormManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync (the form,
        /// then every field with HasAnswers).
        /// Response Details: The form, or null.
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>The form, or null.</returns>
        public async Task<DocumentFormResult?> GetFormAsync(int documentId)
        {
            var parameters = NewParameters(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, documentId, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentFormManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<DocumentFormResult>();
                row?.Fields = [.. await grid.ReadAsync<DocumentFormFieldResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return form;
        }

        /// <summary>
        /// Reads one page of the submissions of an online form of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The submissions grid of the Form Submissions page.
        /// Request Flow: IDocumentFormService.GetSubmissionsAsync() -> IDocumentFormRepository.GetSubmissionListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The status filter, the search, the paging and the sort are passed as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.DocumentFormManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DocumentFormSubmissionListResult, or null.
        /// </remarks>
        /// <param name="query">The form, the status filter and the paging, search and sort values.</param>
        /// <returns>The page and the total count, or null.</returns>
        public async Task<PagedResult<DocumentFormSubmissionListResult>?> GetSubmissionListAsync(DocumentFormSubmissionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Five);
            AddSubmissionQuery(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentFormManage, parameters, async grid => grid.IsConsumed ? null : new PagedResult<DocumentFormSubmissionListResult>
            {
                Items = [.. await grid.ReadAsync<DocumentFormSubmissionListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one submission of the parish with its answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The submission detail of the Form Submissions page.
        /// Request Flow: IDocumentFormService.GetSubmissionAsync() -> IDocumentFormRepository.GetSubmissionAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A submission of another parish has no result set.
        /// Repository Interaction: Runs StoredProcedure.DocumentFormManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync (the
        /// submission, then the answers).
        /// Response Details: The submission, or null.
        /// </remarks>
        /// <param name="id">The submission.</param>
        /// <returns>The submission, or null.</returns>
        public async Task<DocumentFormSubmissionResult?> GetSubmissionAsync(int id)
        {
            var parameters = NewParameters(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var submission = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentFormManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<DocumentFormSubmissionResult>();
                row?.Answers = [.. await grid.ReadAsync<DocumentFormAnswerResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return submission;
        }

        /// <summary>
        /// Reads the export rows of the submissions of an online form of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Form Submissions page.
        /// Request Flow: IDocumentFormService.ExportSubmissionsAsync() -> IDocumentFormRepository.GetExportAsync() -> SQL Server.
        /// Validation Details: None; the service set page 1 and the export limit as the page size.
        /// Business Logic: The same filters and sort as the grid; the answers of the page's submissions come in the same round trip.
        /// Repository Interaction: Runs StoredProcedure.DocumentFormManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync (the form,
        /// the columns, the rows, the total count, the answers).
        /// Response Details: The export rows, or null.
        /// </remarks>
        /// <param name="query">The form, the status filter and the paging, search and sort values.</param>
        /// <returns>The export rows, or null.</returns>
        public async Task<DocumentFormExportResult?> GetExportAsync(DocumentFormSubmissionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Six);
            AddSubmissionQuery(parameters, query);
            var export = await dapperHandler.QueryMultipleAsync(StoredProcedure.DocumentFormManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<DocumentFormExportResult>();
                if (row is not null)
                {
                    row.Columns = [.. await grid.ReadAsync<DocumentFormColumnResult>()];
                    row.Rows = [.. await grid.ReadAsync<DocumentFormSubmissionListResult>()];
                    row.TotalCount = await grid.ReadSingleAsync<int>();
                    row.Answers = [.. await grid.ReadAsync<DocumentFormAnswerCellResult>()];
                }

                return row;
            }, CommandType.StoredProcedure);
            return export;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the whole form of an Online Form document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the form editor.
        /// Request Flow: IDocumentFormService.SaveFormAsync() -> IDocumentFormRepository.SaveFieldsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; DocumentFormDTOValidator ran before the action.
        /// Business Logic: Passes the parish and UserContextData.UserId (the audit columns) and the fields as a table-valued parameter (the options of a choice
        /// field as a JSON array, NULL for any other type); the procedure updates, adds, deletes or deactivates the fields in one transaction.
        /// Repository Interaction: Runs StoredProcedure.DocumentFormManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a DocumentFormStatus.
        /// </remarks>
        /// <param name="input">The form and its fields.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentOutcomeResult> SaveFieldsAsync(DocumentFormDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.One);
            parameters.Add(Params.Common.Id, input.DocumentId, DbType.Int32);
            parameters.Add(Params.DocumentForm.Fields, ToFieldTable(input.Fields).AsTableValuedParameter(StoredProcedure.DocumentFormFieldType));
            var outcome = await dapperHandler.QuerySingleAsync<DocumentOutcomeResult>(StoredProcedure.DocumentFormManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Marks one submission of the parish Reviewed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mark Reviewed action of the Form Submissions page.
        /// Request Flow: IDocumentFormService.ReviewSubmissionAsync() -> IDocumentFormRepository.ReviewAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (ReviewedBy); a reviewed submission stays as it is.
        /// Repository Interaction: Runs StoredProcedure.DocumentFormManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="id">The submission.</param>
        /// <returns>The outcome.</returns>
        public async Task<DocumentOutcomeResult> ReviewAsync(int id)
        {
            var parameters = NewParameters(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DocumentOutcomeResult>(StoredProcedure.DocumentFormManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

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
        /// Adds the form, the status filter and the paging, search and sort values of a submissions query as given.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="query">The submissions query.</param>
        public static void AddSubmissionQuery(DynamicParameters parameters, DocumentFormSubmissionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(query);
            parameters.Add(Params.Common.Id, query.DocumentId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
        }

        /// <summary>
        /// Builds the field table of a form save: one row per field in the order sent (RowNo), the trimmed texts, the options of a choice field as a JSON
        /// array (NULL for any other type or when there is none).
        /// </summary>
        /// <param name="fields">The fields.</param>
        /// <returns>The table to pass as StoredProcedure.DocumentFormFieldType.</returns>
        public static DataTable ToFieldTable(IReadOnlyList<DocumentFormFieldDTO> fields)
        {
            ArgumentNullException.ThrowIfNull(fields);
            var table = new DataTable();
            table.Columns.Add("RowNo", typeof(int));
            table.Columns.Add(nameof(DocumentFormFieldDTO.Id), typeof(int));
            table.Columns.Add(nameof(DocumentFormFieldDTO.Label), typeof(string));
            table.Columns.Add(nameof(DocumentFormFieldDTO.FieldType), typeof(byte));
            table.Columns.Add(nameof(DocumentFormFieldDTO.IsRequired), typeof(bool));
            table.Columns.Add(nameof(DocumentFormFieldDTO.Options), typeof(string));
            table.Columns.Add(nameof(DocumentFormFieldDTO.HelpText), typeof(string));
            table.Columns.Add(nameof(DocumentFormFieldDTO.SortOrder), typeof(int));
            table.Columns.Add(nameof(DocumentFormFieldDTO.IsActive), typeof(bool));
            for (int index = 0; index < fields.Count; index++)
            {
                var field = fields[index];
                bool isChoice = field.FieldType is DocumentFormLimits.FieldSingleChoice or DocumentFormLimits.FieldMultipleChoice;
                string? options = isChoice && field.Options.Count > 0 ? CommonMethods.SerializeObject(field.Options.Select(option => option.Trim()).ToList()) : null;
                table.Rows.Add(index + 1, field.Id is > 0 ? field.Id : DBNull.Value, field.Label.Trim(), field.FieldType, field.IsRequired, (object?)options ?? DBNull.Value,
                    (object?)ConversionHelper.TrimToNull(field.HelpText) ?? DBNull.Value, field.SortOrder, field.IsActive);
            }

            return table;
        }

        #endregion Helpers
    }
}
