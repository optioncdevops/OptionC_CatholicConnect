namespace CatholicConnect.Parish.Infrastructure.Repositories.FamilyImport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IFamilyImportRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_FamilyImport_Manage through IDapperHandler for the parish and the caller of UserContextData; the rows of an upload travel in the table
    ///   types Parish.FamilyImportFamilyType and Parish.FamilyImportMemberType (a password is encrypted by the procedure and never read back); only Result DTOs
    ///   leave this layer.
    /// </summary>
    public class FamilyImportRepository(IDapperHandler dapperHandler, UserContextData userContext): IFamilyImportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the pending families and members upload of the signed-in user's parish with its counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary of the import page.
        /// Request Flow: IFamilyImportService.GetSummaryAsync() -> IFamilyImportRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: One pending upload per parish; none is a normal state.
        /// Repository Interaction: Runs StoredProcedure.FamilyImportManage with ActionId DefaultNumber.Four (summary) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The summary, or null.
        /// </remarks>
        /// <returns>The summary, or null.</returns>
        public async Task<FamilyImportSummaryResult?> GetSummaryAsync()
        {
            var parameters = Scope(DefaultNumber.Four);
            var summary = await dapperHandler.QueryFirstOrDefaultAsync<FamilyImportSummaryResult>(StoredProcedure.FamilyImportManage, parameters, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Reads one page of the pending family rows of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Families grids of the import page.
        /// Request Flow: IFamilyImportService.GetFamilyRowsAsync() -> IFamilyImportRepository.GetFamilyRowsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search, sort and filter as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.FamilyImportManage with ActionId DefaultNumber.Five (family rows) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FamilyImportFamilyRowResult (ErrorFlags set, Errors empty).
        /// </remarks>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FamilyImportFamilyRowResult>> GetFamilyRowsAsync(ImportRowQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyImportManage, parameters, async grid => new PagedResult<FamilyImportFamilyRowResult>
            {
                Items = [.. await grid.ReadAsync<FamilyImportFamilyRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the pending member rows of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members grids of the import page.
        /// Request Flow: IFamilyImportService.GetMemberRowsAsync() -> IFamilyImportRepository.GetMemberRowsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search, sort and filter as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.FamilyImportManage with ActionId DefaultNumber.Seven (member rows) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FamilyImportMemberRowResult (ErrorFlags set, Errors empty).
        /// </remarks>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FamilyImportMemberRowResult>> GetMemberRowsAsync(ImportRowQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Seven);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyImportManage, parameters, async grid => new PagedResult<FamilyImportMemberRowResult>
            {
                Items = [.. await grid.ReadAsync<FamilyImportMemberRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the lists of the families and members template and the code setting of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the drop-down lists of the template.
        /// Request Flow: IFamilyImportService.GetTemplateAsync() -> IFamilyImportRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Eight result sets read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.FamilyImportManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists and the setting.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<FamilyImportOptionsResult> GetOptionsAsync()
        {
            var parameters = Scope(DefaultNumber.Six);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyImportManage, parameters, async grid => new FamilyImportOptionsResult
            {
                Prefixes = [.. await grid.ReadAsync<LookupResult>()],
                BloodGroups = [.. await grid.ReadAsync<LookupResult>()],
                MissionParishes = [.. await grid.ReadAsync<LookupResult>()],
                Countries = [.. await grid.ReadAsync<LookupResult>()],
                States = [.. await grid.ReadAsync<LookupResult>()],
                Ethnicities = [.. await grid.ReadAsync<LookupResult>()],
                RelationshipTypes = [.. await grid.ReadAsync<LookupResult>()],
                IsAutoCode = (await grid.ReadFirstOrDefaultAsync<ImportSettingResult>() ?? new ImportSettingResult()).IsAutoCode
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Replaces the pending families and members upload of the signed-in user's parish with the rows of a new file and checks them.
        /// </summary>
        /// <remarks>
        /// Purpose: The upload of the import page.
        /// Request Flow: IFamilyImportService.UploadAsync() -> IFamilyImportRepository.StageAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the rows go as the table types StoredProcedure.FamilyImportFamilyType and StoredProcedure.FamilyImportMemberType.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId (the uploader); the procedure links the members to their family by the family
        /// ref, resolves the names, checks every rule set-based (a family is imported whole or not at all) and encrypts the passwords in one transaction.
        /// Repository Interaction: Runs StoredProcedure.FamilyImportManage with ActionId DefaultNumber.One (stage) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The summary of the new pending upload, BatchId 0 when the parish no longer exists.
        /// </remarks>
        /// <param name="fileName">The name of the uploaded file.</param>
        /// <param name="families">The rows of the Families sheet.</param>
        /// <param name="members">The rows of the Members sheet.</param>
        /// <returns>The summary.</returns>
        public async Task<FamilyImportSummaryResult> StageAsync(string fileName, IReadOnlyList<FamilyImportFamilyDTO> families, IReadOnlyList<FamilyImportMemberDTO> members)
        {
            ArgumentNullException.ThrowIfNull(families);
            ArgumentNullException.ThrowIfNull(members);
            using var familyTable = ToFamilyTable(families);
            using var memberTable = ToMemberTable(members);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.FamilyImport.FileName, fileName, DbType.String, size: ImportLimits.FileNameMaxLength);
            parameters.Add(Params.FamilyImport.Families, familyTable.AsTableValuedParameter(StoredProcedure.FamilyImportFamilyType));
            parameters.Add(Params.FamilyImport.Members, memberTable.AsTableValuedParameter(StoredProcedure.FamilyImportMemberType));
            var summary = await dapperHandler.QuerySingleAsync<FamilyImportSummaryResult>(StoredProcedure.FamilyImportManage, parameters, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Saves the families without an error of the pending upload of the signed-in user's parish with their members and removes the upload.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm button of the import page.
        /// Request Flow: IFamilyImportService.ConfirmAsync() -> IFamilyImportRepository.ConfirmAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure refuses a batch that is not the pending upload, checks the
        /// codes and e-mails again and saves the families, the sign-in rows, the members, their sacrament rows and the heads in one transaction.
        /// Repository Interaction: Runs StoredProcedure.FamilyImportManage with ActionId DefaultNumber.Two (confirm) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: an ImportCommitStatus with the counts.
        /// </remarks>
        /// <param name="batchId">The pending upload the user reviewed.</param>
        /// <returns>The outcome.</returns>
        public async Task<FamilyImportCommitResult> ConfirmAsync(int batchId)
        {
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.FamilyImport.BatchId, batchId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyImportCommitResult>(StoredProcedure.FamilyImportManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the pending families and members upload of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discard button of the import page.
        /// Request Flow: IFamilyImportService.DiscardAsync() -> IFamilyImportRepository.DiscardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The rows go with the upload (ON DELETE CASCADE).
        /// Repository Interaction: Runs StoredProcedure.FamilyImportManage with ActionId DefaultNumber.Three (discard) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 removed, 0 nothing pending.
        /// </remarks>
        /// <returns>The outcome.</returns>
        public async Task<int> DiscardAsync()
        {
            var parameters = Scope(DefaultNumber.Three);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.FamilyImportManage, parameters, CommandType.StoredProcedure);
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
        /// Adds the filter, paging, search and sort of a row page.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="query">The query.</param>
        public static void AddPaging(DynamicParameters parameters, ImportRowQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(query);
            parameters.Add(Params.FamilyImport.HasErrors, query.HasErrors, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
        }

        /// <summary>
        /// Builds the table-valued parameter of the family rows of an upload (the columns in the order of Parish.FamilyImportFamilyType; an empty cell is DBNull).
        /// </summary>
        /// <param name="families">The rows of the Families sheet.</param>
        /// <returns>The table to pass as StoredProcedure.FamilyImportFamilyType.</returns>
        public static DataTable ToFamilyTable(IReadOnlyList<FamilyImportFamilyDTO> families)
        {
            ArgumentNullException.ThrowIfNull(families);
            var table = new DataTable();
            table.Columns.Add(nameof(FamilyImportFamilyDTO.RowNo), typeof(int));
            foreach (string column in new[] { nameof(FamilyImportFamilyDTO.FamilyRef), nameof(FamilyImportFamilyDTO.Code), nameof(FamilyImportFamilyDTO.Name), nameof(FamilyImportFamilyDTO.HomePhone),
                                              nameof(FamilyImportFamilyDTO.Email), nameof(FamilyImportFamilyDTO.MissionParish), nameof(FamilyImportFamilyDTO.AddressLine1),
                                              nameof(FamilyImportFamilyDTO.AddressLine2), nameof(FamilyImportFamilyDTO.City), nameof(FamilyImportFamilyDTO.State), nameof(FamilyImportFamilyDTO.ZipCode),
                                              nameof(FamilyImportFamilyDTO.Country) })
            {
                table.Columns.Add(column, typeof(string));
            }

            foreach (var row in families)
            {
                table.Rows.Add(row.RowNo, Cell(row.FamilyRef), Cell(row.Code), Cell(row.Name), Cell(row.HomePhone), Cell(row.Email), Cell(row.MissionParish), Cell(row.AddressLine1),
                    Cell(row.AddressLine2), Cell(row.City), Cell(row.State), Cell(row.ZipCode), Cell(row.Country));
            }

            return table;
        }

        /// <summary>
        /// Builds the table-valued parameter of the member rows of an upload (the columns in the order of Parish.FamilyImportMemberType; an empty cell is DBNull).
        /// </summary>
        /// <param name="members">The rows of the Members sheet.</param>
        /// <returns>The table to pass as StoredProcedure.FamilyImportMemberType.</returns>
        public static DataTable ToMemberTable(IReadOnlyList<FamilyImportMemberDTO> members)
        {
            ArgumentNullException.ThrowIfNull(members);
            var table = new DataTable();
            table.Columns.Add(nameof(FamilyImportMemberDTO.RowNo), typeof(int));
            foreach (string column in new[] { nameof(FamilyImportMemberDTO.FamilyRef), nameof(FamilyImportMemberDTO.Code), nameof(FamilyImportMemberDTO.IsHead), nameof(FamilyImportMemberDTO.Prefix),
                                              nameof(FamilyImportMemberDTO.FirstName), nameof(FamilyImportMemberDTO.MiddleName), nameof(FamilyImportMemberDTO.LastName),
                                              nameof(FamilyImportMemberDTO.DateOfBirth), nameof(FamilyImportMemberDTO.Gender), nameof(FamilyImportMemberDTO.Hispanic),
                                              nameof(FamilyImportMemberDTO.Ethnicity), nameof(FamilyImportMemberDTO.Relationship), nameof(FamilyImportMemberDTO.Email),
                                              nameof(FamilyImportMemberDTO.Mobile), nameof(FamilyImportMemberDTO.BloodGroup), nameof(FamilyImportMemberDTO.MaritalStatus),
                                              nameof(FamilyImportMemberDTO.SignInAccess), nameof(FamilyImportMemberDTO.LoginEmail), nameof(FamilyImportMemberDTO.Password) })
            {
                table.Columns.Add(column, typeof(string));
            }

            foreach (var row in members)
            {
                table.Rows.Add(row.RowNo, Cell(row.FamilyRef), Cell(row.Code), Cell(row.IsHead), Cell(row.Prefix), Cell(row.FirstName), Cell(row.MiddleName), Cell(row.LastName),
                    Cell(row.DateOfBirth), Cell(row.Gender), Cell(row.Hispanic), Cell(row.Ethnicity), Cell(row.Relationship), Cell(row.Email), Cell(row.Mobile), Cell(row.BloodGroup),
                    Cell(row.MaritalStatus), Cell(row.SignInAccess), Cell(row.LoginEmail), Cell(row.Password));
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
