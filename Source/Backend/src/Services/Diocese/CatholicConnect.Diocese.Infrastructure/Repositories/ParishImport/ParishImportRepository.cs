namespace CatholicConnect.Diocese.Infrastructure.Repositories.ParishImport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishImportRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_ParishImport_Manage through IDapperHandler; the diocese and the creator come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ParishImportRepository(IDapperHandler dapperHandler, UserContextData userContext): IParishImportRepository
    {
        #region POST Methods

        /// <summary>
        /// Checks the rows of a workbook against the parishes and accounts of the signed-in user's diocese without changing anything.
        /// </summary>
        /// <remarks>
        /// Purpose: Find the rows whose id or e-mail is already used, whose administrator e-mail is already an account, or whose vicariate, state or pastor is not valid.
        /// Request Flow: IParishImportService.AnalyzeImportAsync() -> IParishImportRepository.CheckRowsAsync() -> SQL Server.
        /// Validation Details: None; the service has already validated the shape of every row.
        /// Business Logic: Passes the rows as one JSON array and UserContextData.DioceseId; the procedure compares with the live rows.
        /// Repository Interaction: Runs StoredProcedure.ParishImportManage with ActionId DefaultNumber.One (check) through IDapperHandler.QueryAsync.
        /// Response Details: One row per failed check (row number and error code); empty when every row can be saved.
        /// </remarks>
        /// <param name="rows">The rows read from the workbook.</param>
        /// <returns>The failed checks.</returns>
        public async Task<List<ParishImportCheckResult>> CheckRowsAsync(IReadOnlyList<ParishImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.ParishImport.Rows, CommonMethods.SerializeObject(rows), DbType.String);
            var errors = await dapperHandler.QueryAsync<ParishImportCheckResult>(StoredProcedure.ParishImportManage, parameters, CommandType.StoredProcedure);
            return [.. errors];
        }

        /// <summary>
        /// Saves every row of a workbook as a parish with its administrator account in the signed-in user's diocese, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: IParishImportService.CommitImportAsync() -> IParishImportRepository.CommitRowsAsync() -> SQL Server.
        /// Validation Details: None; the procedure re-checks every row because another user may have added data since the validation.
        /// Business Logic: Passes the rows, UserContextData.DioceseId and UserContextData.UserId as CreatedBy; one transaction; automatic ids reserve one block of numbers.
        /// Repository Interaction: Runs StoredProcedure.ParishImportManage with ActionId DefaultNumber.Two (commit) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The rows that could not be saved (nothing is then saved) and the number of rows saved.
        /// </remarks>
        /// <param name="rows">The rows read from the workbook.</param>
        /// <returns>The outcome of the commit.</returns>
        public async Task<ParishImportOutcomeResult> CommitRowsAsync(IReadOnlyList<ParishImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.ParishImport.Rows, CommonMethods.SerializeObject(rows), DbType.String);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishImportManage, parameters, async grid =>
            {
                var errors = await grid.ReadAsync<ParishImportCheckResult>();
                int imported = await grid.ReadSingleAsync<int>();
                return new ParishImportOutcomeResult { Errors = [.. errors], ImportedRows = imported };
            }, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
