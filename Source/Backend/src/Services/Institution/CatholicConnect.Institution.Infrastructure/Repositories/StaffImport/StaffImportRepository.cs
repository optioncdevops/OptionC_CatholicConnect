namespace CatholicConnect.Institution.Infrastructure.Repositories.StaffImport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStaffImportRepository for the Institution microservice (Institutions phase IN3, item IN3-5).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_StaffImport_Manage (script 729) through IDapperHandler with the rows as one JSON array; the institution and the caller come from UserContextData.
    /// </summary>
    public class StaffImportRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffImportRepository
    {
        #region POST Methods

        /// <summary>
        /// Checks the rows in the database without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The check step of Import Staff.
        /// Request Flow: StaffImportService.AnalyzeImportAsync() -> StaffImportRepository.CheckRowsAsync() -> SQL Server.
        /// Validation Details: The service checked the shape of every row.
        /// Business Logic: The role by name, duplicates, Can Sign In (e-mail, Admin caller) are checked in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.StaffImportManage with ActionId DefaultNumber.One through IDapperHandler.QueryAsync.
        /// Response Details: Every finding.
        /// </remarks>
        /// <param name="rows">The rows without a shape error.</param>
        /// <returns>Every finding.</returns>
        public async Task<List<StaffImportFindingResult>> CheckRowsAsync(IReadOnlyList<StaffImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.StaffImport.Rows, CommonMethods.SerializeObject(rows), DbType.String, size: -1);
            return [.. await dapperHandler.QueryAsync<StaffImportFindingResult>(StoredProcedure.StaffImportManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Checks the rows again and saves every row without an error in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm step of Import Staff.
        /// Request Flow: StaffImportService.CommitImportAsync() -> StaffImportRepository.CommitRowsAsync() -> SQL Server.
        /// Validation Details: The service checked the shape of every row again.
        /// Business Logic: One transaction; CreatedBy is UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.StaffImportManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync (errors, count, staff ids).
        /// Response Details: The errors of the rows not saved, the count saved and the staff rows to invite.
        /// </remarks>
        /// <param name="rows">The rows without a shape error.</param>
        /// <returns>The outcome of the commit.</returns>
        public async Task<StaffImportOutcomeResult> CommitRowsAsync(IReadOnlyList<StaffImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.StaffImport.Rows, CommonMethods.SerializeObject(rows), DbType.String, size: -1);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffImportManage, parameters, async grid => new StaffImportOutcomeResult { Errors = [.. await grid.ReadAsync<StaffImportFindingResult>()], ImportedRows = await grid.ReadSingleAsync<int>(), SignInStaffIds = [.. await grid.ReadAsync<int>()] }, CommandType.StoredProcedure);
        }

        #endregion POST Methods
    }
}
