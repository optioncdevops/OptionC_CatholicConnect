namespace CatholicConnect.Parish.Infrastructure.Repositories.StaffImport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStaffImportRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StaffImport_Manage through IDapperHandler for the parish and the caller of UserContextData; the rows of an upload travel in the table
    ///   type Parish.StaffImportRowType (the password is encrypted by the procedure and never read back); only Result DTOs leave this layer.
    /// </summary>
    public class StaffImportRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffImportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the pending staff upload of the signed-in user's parish with its counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary of the import page.
        /// Request Flow: IStaffImportService.GetSummaryAsync() -> IStaffImportRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: One pending upload per parish; none is a normal state.
        /// Repository Interaction: Runs StoredProcedure.StaffImportManage with ActionId DefaultNumber.Four (summary) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The summary, or null.
        /// </remarks>
        /// <returns>The summary, or null.</returns>
        public async Task<StaffImportSummaryResult?> GetSummaryAsync()
        {
            var parameters = Scope(DefaultNumber.Four);
            var summary = await dapperHandler.QueryFirstOrDefaultAsync<StaffImportSummaryResult>(StoredProcedure.StaffImportManage, parameters, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Reads one page of the pending staff rows of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The grids of the import page (all rows, the rows with an error, the rows without).
        /// Request Flow: IStaffImportService.GetRowsAsync() -> IStaffImportRepository.GetRowsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search, sort and filter as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StaffImportManage with ActionId DefaultNumber.Five (rows) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StaffImportRowResult (ErrorFlags set, Errors empty).
        /// </remarks>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StaffImportRowResult>> GetRowsAsync(ImportRowQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.StaffImport.HasErrors, query.HasErrors, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffImportManage, parameters, async grid => new PagedResult<StaffImportRowResult>
            {
                Items = [.. await grid.ReadAsync<StaffImportRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the lists of the staff template and the code setting of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the drop-down lists of the template.
        /// Request Flow: IStaffImportService.GetTemplateAsync() -> IStaffImportRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Six result sets read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StaffImportManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists and the setting.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<ImportOptionsResult> GetOptionsAsync()
        {
            var parameters = Scope(DefaultNumber.Six);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffImportManage, parameters, async grid => new ImportOptionsResult
            {
                Prefixes = [.. await grid.ReadAsync<LookupResult>()],
                BloodGroups = [.. await grid.ReadAsync<LookupResult>()],
                MissionParishes = [.. await grid.ReadAsync<LookupResult>()],
                Countries = [.. await grid.ReadAsync<LookupResult>()],
                States = [.. await grid.ReadAsync<LookupResult>()],
                IsAutoCode = (await grid.ReadFirstOrDefaultAsync<ImportSettingResult>() ?? new ImportSettingResult()).IsAutoCode
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Replaces the pending staff upload of the signed-in user's parish with the rows of a new file and checks them.
        /// </summary>
        /// <remarks>
        /// Purpose: The upload of the import page.
        /// Request Flow: IStaffImportService.UploadAsync() -> IStaffImportRepository.StageAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the rows go as the table type StoredProcedure.StaffImportRowType.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId (the uploader); the procedure resolves the names, checks every rule set-based and
        /// encrypts the passwords in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StaffImportManage with ActionId DefaultNumber.One (stage) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The summary of the new pending upload, BatchId 0 when the parish no longer exists.
        /// </remarks>
        /// <param name="fileName">The name of the uploaded file.</param>
        /// <param name="rows">The rows of the Staff sheet.</param>
        /// <returns>The summary.</returns>
        public async Task<StaffImportSummaryResult> StageAsync(string fileName, IReadOnlyList<StaffImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            using var table = ToRowTable(rows);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.StaffImport.FileName, fileName, DbType.String, size: ImportLimits.FileNameMaxLength);
            parameters.Add(Params.StaffImport.Rows, table.AsTableValuedParameter(StoredProcedure.StaffImportRowType));
            var summary = await dapperHandler.QuerySingleAsync<StaffImportSummaryResult>(StoredProcedure.StaffImportManage, parameters, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Saves the rows without an error of the pending staff upload of the signed-in user's parish and removes the upload.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm button of the import page.
        /// Request Flow: IStaffImportService.ConfirmAsync() -> IStaffImportRepository.ConfirmAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure refuses a batch that is not the pending upload, checks the
        /// codes and sign-in e-mails again and saves the sign-in, role, contact and staff rows in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StaffImportManage with ActionId DefaultNumber.Two (confirm) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: an ImportCommitStatus with the counts.
        /// </remarks>
        /// <param name="batchId">The pending upload the user reviewed.</param>
        /// <returns>The outcome.</returns>
        public async Task<StaffImportCommitResult> ConfirmAsync(int batchId)
        {
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.StaffImport.BatchId, batchId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StaffImportCommitResult>(StoredProcedure.StaffImportManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the pending staff upload of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discard button of the import page.
        /// Request Flow: IStaffImportService.DiscardAsync() -> IStaffImportRepository.DiscardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The rows go with the upload (ON DELETE CASCADE).
        /// Repository Interaction: Runs StoredProcedure.StaffImportManage with ActionId DefaultNumber.Three (discard) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 removed, 0 nothing pending.
        /// </remarks>
        /// <returns>The outcome.</returns>
        public async Task<int> DiscardAsync()
        {
            var parameters = Scope(DefaultNumber.Three);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.StaffImportManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the parish of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the rows of an upload (the columns in the order of Parish.StaffImportRowType; an empty cell is DBNull).
        /// </summary>
        /// <param name="rows">The rows of the Staff sheet.</param>
        /// <returns>The table to pass as StoredProcedure.StaffImportRowType.</returns>
        public static DataTable ToRowTable(IReadOnlyList<StaffImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var table = new DataTable();
            table.Columns.Add(nameof(StaffImportRowDTO.RowNo), typeof(int));
            foreach (string column in new[] { nameof(StaffImportRowDTO.Code), nameof(StaffImportRowDTO.Prefix), nameof(StaffImportRowDTO.FirstName), nameof(StaffImportRowDTO.MiddleName),
                                              nameof(StaffImportRowDTO.LastName), nameof(StaffImportRowDTO.Gender), nameof(StaffImportRowDTO.DateOfBirth), nameof(StaffImportRowDTO.BloodGroup),
                                              nameof(StaffImportRowDTO.MissionParish), nameof(StaffImportRowDTO.Mobile), nameof(StaffImportRowDTO.Email), nameof(StaffImportRowDTO.AddressLine1),
                                              nameof(StaffImportRowDTO.AddressLine2), nameof(StaffImportRowDTO.City), nameof(StaffImportRowDTO.State), nameof(StaffImportRowDTO.ZipCode),
                                              nameof(StaffImportRowDTO.Country), nameof(StaffImportRowDTO.LoginEmail), nameof(StaffImportRowDTO.Password) })
            {
                table.Columns.Add(column, typeof(string));
            }

            foreach (var row in rows)
            {
                table.Rows.Add(row.RowNo, Cell(row.Code), Cell(row.Prefix), Cell(row.FirstName), Cell(row.MiddleName), Cell(row.LastName), Cell(row.Gender), Cell(row.DateOfBirth), Cell(row.BloodGroup),
                    Cell(row.MissionParish), Cell(row.Mobile), Cell(row.Email), Cell(row.AddressLine1), Cell(row.AddressLine2), Cell(row.City), Cell(row.State), Cell(row.ZipCode), Cell(row.Country),
                    Cell(row.LoginEmail), Cell(row.Password));
            }

            return table;
        }

        /// <summary>
        /// The value of a DataTable cell: DBNull for an empty cell, else the text.
        /// </summary>
        /// <param name="value">The text of the sheet cell.</param>
        /// <returns>The cell value.</returns>
        public static object Cell(string? value)
        {
            return (object?)value ?? DBNull.Value;
        }

        #endregion Helpers
    }
}
