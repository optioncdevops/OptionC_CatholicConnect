namespace CatholicConnect.Donor.Infrastructure.Repositories.DonorImport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDonorImportRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_DonorImport_Manage through IDapperHandler with the names of Params. Every call passes @OrgId = UserContextData.OrganizationId
    ///   and @UserId = UserContextData.UserId; multi-row inputs travel as table-valued parameters, never as CSV.
    /// </summary>
    public class DonorImportRepository(IDapperHandler dapperHandler, UserContextData userContext): IDonorImportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the status of each e-mail in the organisation of the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The e-mail column of the preview and the check of Commit.
        /// Request Flow: DonorImportService -> DonorImportRepository.GetEmailStatusesAsync() -> Donor.usp_DonorImport_Manage.
        /// Validation Details: None.
        /// Business Logic: The e-mails travel as the table type StoredProcedure.ImportEmailListType.
        /// Repository Interaction: ActionId 1 (DefaultNumber.One) through IDapperHandler.QueryAsync.
        /// Response Details: One row per distinct e-mail.
        /// </remarks>
        /// <param name="emails">The e-mails.</param>
        /// <returns>The statuses.</returns>
        public async Task<List<DonorImportEmailStatusResult>> GetEmailStatusesAsync(IReadOnlyCollection<string> emails)
        {
            ArgumentNullException.ThrowIfNull(emails);
            using var table = new DataTable();
            table.Columns.Add(nameof(DonorImportEmailStatusResult.Email), typeof(string));
            foreach (string email in emails)
            {
                table.Rows.Add(email);
            }

            var parameters = Scoped(DefaultNumber.One);
            parameters.Add(Params.DonorImport.Emails, table.AsTableValuedParameter(StoredProcedure.ImportEmailListType));
            var rows = await dapperHandler.QueryAsync<DonorImportEmailStatusResult>(StoredProcedure.DonorImportManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Returns one page of the revert list of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Revert Last Import dialog.
        /// Request Flow: DonorImportService.GetRevertListAsync() -> DonorImportRepository.GetRevertListAsync() -> Donor.usp_DonorImport_Manage.
        /// Validation Details: None; DonorImportQueryDTOValidator ran before the action.
        /// Business Logic: Passes paging, search and sort as given.
        /// Repository Interaction: ActionId 3 (DefaultNumber.Three) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DonorImportRevertItemResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<DonorImportRevertItemResult>> GetRevertListAsync(DonorImportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scoped(DefaultNumber.Three);
            RepositoryPaging.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonorImportManage, parameters, async grid => new PagedResult<DonorImportRevertItemResult> { Items = [.. await grid.ReadAsync<DonorImportRevertItemResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Imports validated rows in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save step of Import Donors.
        /// Request Flow: DonorImportService.CommitAsync() -> DonorImportRepository.CommitAsync() -> Donor.usp_DonorImport_Manage.
        /// Validation Details: None; the service validated every row.
        /// Business Logic: The rows travel as the table type StoredProcedure.DonorImportRowType, its 20 columns in their order (CountryId last, script 074).
        /// Repository Interaction: ActionId 2 (DefaultNumber.Two) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The counts.
        /// </remarks>
        /// <param name="rows">The validated rows.</param>
        /// <returns>The counts.</returns>
        public async Task<DonorImportCommitResult> CommitAsync(IReadOnlyList<DonorImportRecord> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            using var table = new DataTable();
            table.Columns.Add(nameof(DonorImportRecord.FirstName), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.LastName), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.Gender), typeof(int));
            table.Columns.Add(nameof(DonorImportRecord.Email), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.DateOfBirth), typeof(DateTime));
            table.Columns.Add(nameof(DonorImportRecord.PhoneNumber), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.JoinDate), typeof(DateTime));
            table.Columns.Add(nameof(DonorImportRecord.PhysicalAddress1), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.PhysicalAddress2), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.PhysicalCity), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.StateAbbr), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.PhysicalZipCode), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.HomeNumber), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.WorkNumber), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.EducationLevel), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.CollegeAttended), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.HighSchoolAttended), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.Occupation), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.Interests), typeof(string));
            table.Columns.Add(nameof(DonorImportRecord.CountryId), typeof(int));
            foreach (var row in rows)
            {
                table.Rows.Add(row.FirstName, row.LastName, row.Gender, row.Email, row.DateOfBirth.ToDateTime(TimeOnly.MinValue), row.PhoneNumber,
                    row.JoinDate.HasValue ? row.JoinDate.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value, Value(row.PhysicalAddress1), Value(row.PhysicalAddress2),
                    Value(row.PhysicalCity), Value(row.StateAbbr), Value(row.PhysicalZipCode), Value(row.HomeNumber), Value(row.WorkNumber), Value(row.EducationLevel),
                    Value(row.CollegeAttended), Value(row.HighSchoolAttended), Value(row.Occupation), Value(row.Interests), row.CountryId.HasValue ? row.CountryId.Value : DBNull.Value);
            }

            var parameters = Scoped(DefaultNumber.Two);
            parameters.Add(Params.DonorImport.Rows, table.AsTableValuedParameter(StoredProcedure.DonorImportRowType));
            var outcome = await dapperHandler.QuerySingleAsync<DonorImportCommitResult>(StoredProcedure.DonorImportManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Reverts the last import of the organisation in one transaction (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The Revert button of the Revert Last Import dialog.
        /// Request Flow: DonorImportService.RevertAsync() -> DonorImportRepository.RevertAsync() -> Donor.usp_DonorImport_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the organisation and the user of the token only.
        /// Repository Interaction: ActionId 4 (DefaultNumber.Four) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome and the count.
        /// </remarks>
        /// <returns>The outcome.</returns>
        public async Task<DonorImportRevertResult> RevertAsync()
        {
            var outcome = await dapperHandler.QuerySingleAsync<DonorImportRevertResult>(StoredProcedure.DonorImportManage, Scoped(DefaultNumber.Four), CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Starts the parameters of a call: the action, the organisation and the user of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameters.</returns>
        private DynamicParameters Scoped(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// The cell value of an optional text: the text, or DBNull when it is null.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <returns>The cell value.</returns>
        private static object Value(string? text)
        {
            return text is null ? DBNull.Value : text;
        }

        #endregion Helpers
    }
}
