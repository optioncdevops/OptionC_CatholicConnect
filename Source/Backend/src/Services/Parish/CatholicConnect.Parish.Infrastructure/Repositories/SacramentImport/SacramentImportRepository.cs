namespace CatholicConnect.Parish.Infrastructure.Repositories.SacramentImport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISacramentImportRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_SacramentImport_Manage through IDapperHandler with the register kind, for the parish and the caller of UserContextData; the rows travel as
    ///   the table type Parish.SacramentImportRowType; only Result DTOs leave this layer.
    /// </summary>
    public class SacramentImportRepository(IDapperHandler dapperHandler, UserContextData userContext): ISacramentImportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the pending upload of the register.
        /// </summary>
        /// <remarks>
        /// Purpose: The step the import page resumes at.
        /// Request Flow: ISacramentImportService.GetSummaryAsync() -> ISacramentImportRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: One pending upload per parish and register.
        /// Repository Interaction: Runs StoredProcedure.SacramentImportManage with ActionId DefaultNumber.Four (summary) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The pending upload, or null.
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <returns>The pending upload, or null.</returns>
        public async Task<SacramentImportSummaryResult?> GetSummaryAsync(SacramentImportKind kind)
        {
            var parameters = Scope(DefaultNumber.Four, kind);
            var summary = await dapperHandler.QueryFirstOrDefaultAsync<SacramentImportSummaryResult>(StoredProcedure.SacramentImportManage, parameters, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Reads one page of the pending rows of the register.
        /// </summary>
        /// <remarks>
        /// Purpose: The review grid of the import page.
        /// Request Flow: ISacramentImportService.GetRowsAsync() -> ISacramentImportRepository.GetRowsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the error filter, the search and the paging; the rows and the count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SacramentImportManage with ActionId DefaultNumber.Five (rows) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SacramentImportRowResult (the messages are added by the service).
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <param name="query">The paging, the error filter and the search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SacramentImportRowResult>> GetRowsAsync(SacramentImportKind kind, ImportRowQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, kind);
            parameters.Add(Params.SacramentImport.HasErrors, query.HasErrors, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SacramentImportManage, parameters, async grid => new PagedResult<SacramentImportRowResult>
            {
                Items = [.. await grid.ReadAsync<SacramentImportRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stages the rows of an upload, replacing the pending upload of the register.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload step of the import page.
        /// Request Flow: ISacramentImportService.UploadAsync() -> ISacramentImportRepository.StageAsync() -> SQL Server.
        /// Validation Details: The service read the workbook; the procedure checks every row.
        /// Business Logic: Passes UserContextData.UserId as the uploader and the rows as a table-valued parameter.
        /// Repository Interaction: Runs StoredProcedure.SacramentImportManage with ActionId DefaultNumber.One (stage) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The summary of the new pending upload.
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <param name="fileName">The name of the uploaded file.</param>
        /// <param name="rows">The rows of the sheet.</param>
        /// <returns>The summary of the pending upload.</returns>
        public async Task<SacramentImportSummaryResult> StageAsync(SacramentImportKind kind, string fileName, IReadOnlyList<SacramentImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            using var table = ToRowTable(rows);
            var parameters = Scope(DefaultNumber.One, kind);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.SacramentImport.FileName, fileName, DbType.String, size: ImportLimits.FileNameMaxLength);
            parameters.Add(Params.SacramentImport.Rows, table.AsTableValuedParameter(StoredProcedure.SacramentImportRowType));
            var summary = await dapperHandler.QuerySingleAsync<SacramentImportSummaryResult>(StoredProcedure.SacramentImportManage, parameters, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Saves the rows without an error of the pending upload as register entries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm step of the import page.
        /// Request Flow: ISacramentImportService.ConfirmAsync() -> ISacramentImportRepository.ConfirmAsync() -> SQL Server.
        /// Validation Details: ImportConfirmDTOValidator ran before the action.
        /// Business Logic: Passes UserContextData.UserId as the creator; the procedure checks the conflicts again and saves in one transaction.
        /// Repository Interaction: Runs StoredProcedure.SacramentImportManage with ActionId DefaultNumber.Two (confirm) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome and the counts.
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <param name="batchId">The pending upload.</param>
        /// <returns>The outcome and the counts.</returns>
        public async Task<SacramentImportCommitResult> ConfirmAsync(SacramentImportKind kind, int batchId)
        {
            var parameters = Scope(DefaultNumber.Two, kind);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.SacramentImport.BatchId, batchId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SacramentImportCommitResult>(StoredProcedure.SacramentImportManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes the pending upload of the register.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discard button of the import page.
        /// Request Flow: ISacramentImportService.DiscardAsync() -> ISacramentImportRepository.DiscardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The rows go with the upload.
        /// Repository Interaction: Runs StoredProcedure.SacramentImportManage with ActionId DefaultNumber.Three (discard) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 when an upload was deleted, else 0.
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <returns>1 when an upload was deleted, else 0.</returns>
        public async Task<int> DiscardAsync(SacramentImportKind kind)
        {
            var parameters = Scope(DefaultNumber.Three, kind);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.SacramentImportManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the register kind and the parish of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="kind">The register.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, SacramentImportKind kind)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.SacramentImport.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the rows (the columns of Parish.SacramentImportRowType, in order).
        /// </summary>
        /// <param name="rows">The rows of the sheet.</param>
        /// <returns>The table.</returns>
        public static DataTable ToRowTable(IReadOnlyList<SacramentImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var table = new DataTable();
            table.Columns.Add(nameof(SacramentImportRowDTO.RowNo), typeof(int));
            foreach (string column in Columns)
            {
                table.Columns.Add(column, typeof(string));
            }

            foreach (var row in rows)
            {
                table.Rows.Add(row.RowNo, Cell(row.Code), Cell(row.MemberCode), Cell(row.FirstName), Cell(row.MiddleName), Cell(row.LastName), Cell(row.Gender), Cell(row.DateOfBirth),
                    Cell(row.PlaceOfBirth), Cell(row.FatherName), Cell(row.MotherName), Cell(row.ChristianName), Cell(row.SacramentDate), Cell(row.OtherDate), Cell(row.Place),
                    Cell(row.MinisterName), Cell(row.FirstPerson), Cell(row.SecondPerson), Cell(row.SpouseMemberCode), Cell(row.SpouseFirstName), Cell(row.SpouseMiddleName),
                    Cell(row.SpouseLastName), Cell(row.SpouseDateOfBirth), Cell(row.SpouseFatherName), Cell(row.SpouseMotherName), Cell(row.BookNumber), Cell(row.BookPage),
                    Cell(row.EntryNumber), Cell(row.Notations), Cell(row.Remarks));
            }

            return table;
        }

        /// <summary>
        /// Gets the text columns of the table type after RowNo, in the order of Parish.SacramentImportRowType.
        /// </summary>
        public static IReadOnlyList<string> Columns { get; } =
        [
            nameof(SacramentImportRowDTO.Code), nameof(SacramentImportRowDTO.MemberCode), nameof(SacramentImportRowDTO.FirstName), nameof(SacramentImportRowDTO.MiddleName),
            nameof(SacramentImportRowDTO.LastName), nameof(SacramentImportRowDTO.Gender), nameof(SacramentImportRowDTO.DateOfBirth), nameof(SacramentImportRowDTO.PlaceOfBirth),
            nameof(SacramentImportRowDTO.FatherName), nameof(SacramentImportRowDTO.MotherName), nameof(SacramentImportRowDTO.ChristianName), nameof(SacramentImportRowDTO.SacramentDate),
            nameof(SacramentImportRowDTO.OtherDate), nameof(SacramentImportRowDTO.Place), nameof(SacramentImportRowDTO.MinisterName), nameof(SacramentImportRowDTO.FirstPerson),
            nameof(SacramentImportRowDTO.SecondPerson), nameof(SacramentImportRowDTO.SpouseMemberCode), nameof(SacramentImportRowDTO.SpouseFirstName),
            nameof(SacramentImportRowDTO.SpouseMiddleName), nameof(SacramentImportRowDTO.SpouseLastName), nameof(SacramentImportRowDTO.SpouseDateOfBirth),
            nameof(SacramentImportRowDTO.SpouseFatherName), nameof(SacramentImportRowDTO.SpouseMotherName), nameof(SacramentImportRowDTO.BookNumber),
            nameof(SacramentImportRowDTO.BookPage), nameof(SacramentImportRowDTO.EntryNumber), nameof(SacramentImportRowDTO.Notations), nameof(SacramentImportRowDTO.Remarks)
        ];

        /// <summary>
        /// Converts a cell to a parameter value (null becomes DBNull).
        /// </summary>
        /// <param name="value">The cell text.</param>
        /// <returns>The value.</returns>
        public static object Cell(string? value)
        {
            return (object?)value ?? DBNull.Value;
        }

        #endregion Helpers
    }
}
