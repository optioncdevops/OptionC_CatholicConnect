namespace CatholicConnect.Parish.Infrastructure.Interfaces.StaffImport
{
    /// <summary>
    /// Data access of the staff Excel import of the signed-in user's parish (Parish.usp_StaffImport_Manage).
    /// </summary>
    public interface IStaffImportRepository
    {
        /// <summary>
        /// Reads the pending staff upload of the parish with its counts.
        /// </summary>
        /// <returns>The summary, or null when nothing is pending.</returns>
        Task<StaffImportSummaryResult?> GetSummaryAsync();

        /// <summary>
        /// Reads one page of the pending staff rows.
        /// </summary>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>The page and the total count; the Errors of each row are left empty.</returns>
        Task<PagedResult<StaffImportRowResult>> GetRowsAsync(ImportRowQueryDTO query);

        /// <summary>
        /// Reads the lists of the staff template and the code setting.
        /// </summary>
        /// <returns>The lists.</returns>
        Task<ImportOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Replaces the pending staff upload of the parish with the rows of a new file and checks them.
        /// </summary>
        /// <param name="fileName">The name of the uploaded file.</param>
        /// <param name="rows">The rows of the Staff sheet.</param>
        /// <returns>The summary of the new pending upload (BatchId 0 when the parish no longer exists).</returns>
        Task<StaffImportSummaryResult> StageAsync(string fileName, IReadOnlyList<StaffImportRowDTO> rows);

        /// <summary>
        /// Saves the rows without an error of the pending staff upload and removes it.
        /// </summary>
        /// <param name="batchId">The pending upload the user reviewed.</param>
        /// <returns>The outcome and the counts.</returns>
        Task<StaffImportCommitResult> ConfirmAsync(int batchId);

        /// <summary>
        /// Removes the pending staff upload of the parish.
        /// </summary>
        /// <returns>1 when an upload was removed, 0 when nothing was pending.</returns>
        Task<int> DiscardAsync();
    }
}
