namespace CatholicConnect.Diocese.Infrastructure.Interfaces.StaffImport
{
    /// <summary>
    /// Repository interface for the Import Staff page of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the two Diocese.usp_StaffImport_Manage calls used by StaffImportService; the diocese and the creator come from UserContextData.
    /// </summary>
    public interface IStaffImportRepository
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
        Task<List<StaffImportCheckResult>> CheckRowsAsync(IReadOnlyList<StaffImportRowDTO> rows);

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
        Task<StaffImportOutcomeResult> CommitRowsAsync(IReadOnlyList<StaffImportRowDTO> rows, string defaultPassword);

        #endregion POST Methods
    }
}
