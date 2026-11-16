namespace CatholicConnect.Diocese.Infrastructure.Interfaces.VicariateImport
{
    /// <summary>
    /// Repository interface for the Import Vicariate page of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the two Diocese.usp_VicariateImport_Manage calls used by VicariateImportService; the diocese and the creator come from UserContextData.
    /// </summary>
    public interface IVicariateImportRepository
    {
        #region POST Methods

        /// <summary>
        /// Checks the rows of a workbook against the vicariates of the signed-in user's diocese without changing anything.
        /// </summary>
        /// <remarks>
        /// Purpose: Find the rows whose name, e-mail or id is already used, or whose vicar is not an active pastor of the diocese.
        /// Request Flow: IVicariateImportService.AnalyzeImportAsync() -> IVicariateImportRepository.CheckRowsAsync() -> SQL Server.
        /// Validation Details: None; the service has already validated the shape of every row.
        /// Business Logic: Passes the rows as one JSON array and UserContextData.DioceseId; the procedure compares with the live vicariates of the diocese only.
        /// Repository Interaction: Runs StoredProcedure.VicariateImportManage with ActionId DefaultNumber.One (check) through IDapperHandler.QueryAsync.
        /// Response Details: One row per failed check (row number and error code); empty when every row can be saved.
        /// </remarks>
        /// <param name="rows">The rows read from the workbook.</param>
        /// <returns>The failed checks.</returns>
        Task<List<VicariateImportCheckResult>> CheckRowsAsync(IReadOnlyList<VicariateImportRowDTO> rows);

        /// <summary>
        /// Saves every row of a workbook as a vicariate of the signed-in user's diocese, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: IVicariateImportService.CommitImportAsync() -> IVicariateImportRepository.CommitRowsAsync() -> SQL Server.
        /// Validation Details: None; the procedure re-checks every row because another user may have added a vicariate since the validation.
        /// Business Logic: Passes the rows, UserContextData.DioceseId and UserContextData.UserId as CreatedBy; one transaction; automatic ids reserve one block of numbers.
        /// Repository Interaction: Runs StoredProcedure.VicariateImportManage with ActionId DefaultNumber.Two (commit) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The rows that could not be saved (nothing is then saved) and the number of rows saved.
        /// </remarks>
        /// <param name="rows">The rows read from the workbook.</param>
        /// <returns>The outcome of the commit.</returns>
        Task<VicariateImportOutcomeResult> CommitRowsAsync(IReadOnlyList<VicariateImportRowDTO> rows);

        #endregion POST Methods
    }
}
