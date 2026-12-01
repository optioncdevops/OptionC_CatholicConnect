namespace CatholicConnect.DPCommon.Infrastructure.Repositories.Institution
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInstitutionImportRepository for the DPCommon library (the Institutions import, decision IN28).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_InstitutionImport_Manage through IDapperHandler with the rows as one JSON array and the diocese and user of UserContextData; nothing is staged.
    /// </summary>
    public class InstitutionImportRepository(IDapperHandler dapperHandler, UserContextData userContext): IInstitutionImportRepository
    {
        #region POST Methods

        /// <summary>
        /// Checks the rows against the database without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The check step of the import.
        /// Request Flow: IInstitutionImportService.AnalyzeImportAsync() -> IInstitutionImportRepository.CheckRowsAsync() -> SQL Server.
        /// Validation Details: None; the service checked the shape of every row.
        /// Business Logic: The owner, parish, type, recognition date, Admin name, duplicate name (errors) and similar name (warning) of every row.
        /// Repository Interaction: Runs StoredProcedure.InstitutionImportManage with ActionId DefaultNumber.One (check) through IDapperHandler.QueryAsync.
        /// Response Details: Every finding.
        /// </remarks>
        /// <param name="rows">The rows that passed the shape checks.</param>
        /// <returns>Every finding.</returns>
        public async Task<List<InstitutionImportFindingResult>> CheckRowsAsync(IReadOnlyList<InstitutionImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var parameters = Scope(DefaultNumber.One, rows);
            return [.. await dapperHandler.QueryAsync<InstitutionImportFindingResult>(StoredProcedure.InstitutionImportManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Re-checks the rows and saves every row without an error, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The confirm step of the import.
        /// Request Flow: IInstitutionImportService.CommitImportAsync() -> IInstitutionImportRepository.CommitRowsAsync() -> SQL Server.
        /// Validation Details: None; the service checked the shape of every row.
        /// Business Logic: Each saved row gets its starter job roles and, when an Admin e-mail is given, the Admin's staff row; the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InstitutionImportManage with ActionId DefaultNumber.Two (commit) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The error findings of the rows not saved and the number saved.
        /// </remarks>
        /// <param name="rows">The rows that passed the shape checks.</param>
        /// <returns>The error findings and the number saved.</returns>
        public async Task<InstitutionImportOutcomeResult> CommitRowsAsync(IReadOnlyList<InstitutionImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var parameters = Scope(DefaultNumber.Two, rows);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionImportManage, parameters, async grid => new InstitutionImportOutcomeResult
            {
                Errors = [.. await grid.ReadAsync<InstitutionImportFindingResult>()],
                ImportedRows = await grid.ReadSingleAsync<int>()
            }, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese of the signed-in user and the rows as one JSON array.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="rows">The rows.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, IReadOnlyList<InstitutionImportRowDTO> rows)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.InstitutionImport.Rows, CommonMethods.SerializeObject(rows), DbType.String, size: -1);
            return parameters;
        }

        #endregion Helpers
    }
}
