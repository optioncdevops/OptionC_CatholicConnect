namespace CatholicConnect.Diocese.Infrastructure.Repositories.StaffImport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStaffImportRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_StaffImport_Manage through IDapperHandler; the diocese and the creator come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class StaffImportRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffImportRepository
    {
        #region POST Methods

        /// <summary>
        /// Checks the rows of a workbook against the staff, accounts and people of the signed-in user's diocese without changing anything.
        /// </summary>
        /// <remarks>
        /// Purpose: Find the rows whose code, user name or contact e-mail is already used, or whose role, parish, mission parish, state or country is not valid.
        /// Request Flow: IStaffImportService.AnalyzeImportAsync() -> IStaffImportRepository.CheckRowsAsync() -> SQL Server.
        /// Validation Details: None; the service has already validated the shape of every row.
        /// Business Logic: Passes the rows as one JSON array and UserContextData.DioceseId; the procedure compares with the live rows.
        /// Repository Interaction: Runs StoredProcedure.StaffImportManage with ActionId DefaultNumber.One (check) through IDapperHandler.QueryAsync.
        /// Response Details: One row per failed check (row number and error code); empty when every row can be saved.
        /// </remarks>
        /// <param name="rows">The rows read from the workbook.</param>
        /// <returns>The failed checks.</returns>
        public async Task<List<StaffImportCheckResult>> CheckRowsAsync(IReadOnlyList<StaffImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.StaffImport.Rows, CommonMethods.SerializeObject(rows), DbType.String);
            var errors = await dapperHandler.QueryAsync<StaffImportCheckResult>(StoredProcedure.StaffImportManage, parameters, CommandType.StoredProcedure);
            return [.. errors];
        }

        /// <summary>
        /// Saves every row of a workbook as a staff member with a sign-in account in the signed-in user's diocese, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: IStaffImportService.CommitImportAsync() -> IStaffImportRepository.CommitRowsAsync() -> SQL Server.
        /// Validation Details: None; the procedure re-checks every row because another user may have added data since the validation.
        /// Business Logic: Passes the rows, the default password (a separate parameter, never part of the rows), UserContextData.DioceseId and UserContextData.UserId as CreatedBy; one transaction; automatic codes reserve one block of numbers.
        /// Repository Interaction: Runs StoredProcedure.StaffImportManage with ActionId DefaultNumber.Two (commit) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The rows that could not be saved (nothing is then saved) and the number of rows saved.
        /// </remarks>
        /// <param name="rows">The rows read from the workbook.</param>
        /// <param name="defaultPassword">The password every imported account gets.</param>
        /// <returns>The outcome of the commit.</returns>
        public async Task<StaffImportOutcomeResult> CommitRowsAsync(IReadOnlyList<StaffImportRowDTO> rows, string defaultPassword)
        {
            ArgumentNullException.ThrowIfNull(rows);
            ArgumentException.ThrowIfNullOrEmpty(defaultPassword);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.StaffImport.Rows, CommonMethods.SerializeObject(rows), DbType.String);
            parameters.Add(Params.StaffImport.DefaultPassword, defaultPassword, DbType.String);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffImportManage, parameters, async grid =>
            {
                var errors = await grid.ReadAsync<StaffImportCheckResult>();
                int imported = await grid.ReadSingleAsync<int>();
                return new StaffImportOutcomeResult { Errors = [.. errors], ImportedRows = imported };
            }, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
