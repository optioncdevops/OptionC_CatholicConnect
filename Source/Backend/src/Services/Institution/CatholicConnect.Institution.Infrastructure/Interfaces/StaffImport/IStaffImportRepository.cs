namespace CatholicConnect.Institution.Infrastructure.Interfaces.StaffImport
{
    /// <summary>
    /// Data access of Import Staff (decision IN28, Institutions phase IN3 item IN3-5) through Institution.usp_StaffImport_Manage (script 668). The institution and the caller come
    /// from UserContextData; the rows travel as one JSON array (no staging table).
    /// </summary>
    public interface IStaffImportRepository
    {
        #region POST Methods

        /// <summary>
        /// Checks the rows in the database without saving anything (ActionId 1).
        /// </summary>
        /// <param name="rows">The rows without a shape error.</param>
        /// <returns>Every finding.</returns>
        Task<List<StaffImportFindingResult>> CheckRowsAsync(IReadOnlyList<StaffImportRowDTO> rows);

        /// <summary>
        /// Checks the rows again and saves every row without an error in one transaction (ActionId 2).
        /// </summary>
        /// <param name="rows">The rows without a shape error.</param>
        /// <returns>The errors of the rows not saved, the count saved and the staff rows to invite.</returns>
        Task<StaffImportOutcomeResult> CommitRowsAsync(IReadOnlyList<StaffImportRowDTO> rows);

        #endregion POST Methods
    }
}
