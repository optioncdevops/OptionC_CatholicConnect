namespace CatholicConnect.Diocese.Infrastructure.Interfaces.ParishImport
{
    /// <summary>
    /// Repository interface for the Import Parish page of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the two Diocese.usp_ParishImport_Manage calls used by ParishImportService; the diocese and the creator come from UserContextData.
    /// </summary>
    public interface IParishImportRepository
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
        Task<List<ParishImportCheckResult>> CheckRowsAsync(IReadOnlyList<ParishImportRowDTO> rows);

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
        Task<ParishImportOutcomeResult> CommitRowsAsync(IReadOnlyList<ParishImportRowDTO> rows);

        #endregion POST Methods
    }
}
