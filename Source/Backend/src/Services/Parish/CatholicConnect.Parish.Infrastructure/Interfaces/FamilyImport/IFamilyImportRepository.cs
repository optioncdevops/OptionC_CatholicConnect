namespace CatholicConnect.Parish.Infrastructure.Interfaces.FamilyImport
{
    /// <summary>
    /// Data access of the families and members Excel import of the signed-in user's parish (Parish.usp_FamilyImport_Manage).
    /// </summary>
    public interface IFamilyImportRepository
    {
        /// <summary>
        /// Reads the pending families and members upload of the parish with its counts.
        /// </summary>
        /// <returns>The summary, or null when nothing is pending.</returns>
        Task<FamilyImportSummaryResult?> GetSummaryAsync();

        /// <summary>
        /// Reads one page of the pending family rows.
        /// </summary>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>The page and the total count; the Errors of each row are left empty.</returns>
        Task<PagedResult<FamilyImportFamilyRowResult>> GetFamilyRowsAsync(ImportRowQueryDTO query);

        /// <summary>
        /// Reads one page of the pending member rows.
        /// </summary>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>The page and the total count; the Errors of each row are left empty.</returns>
        Task<PagedResult<FamilyImportMemberRowResult>> GetMemberRowsAsync(ImportRowQueryDTO query);

        /// <summary>
        /// Reads the lists of the families and members template and the code setting.
        /// </summary>
        /// <returns>The lists.</returns>
        Task<FamilyImportOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Replaces the pending families and members upload of the parish with the rows of a new file and checks them.
        /// </summary>
        /// <param name="fileName">The name of the uploaded file.</param>
        /// <param name="families">The rows of the Families sheet.</param>
        /// <param name="members">The rows of the Members sheet.</param>
        /// <returns>The summary of the new pending upload (BatchId 0 when the parish no longer exists).</returns>
        Task<FamilyImportSummaryResult> StageAsync(string fileName, IReadOnlyList<FamilyImportFamilyDTO> families, IReadOnlyList<FamilyImportMemberDTO> members);

        /// <summary>
        /// Saves the families without an error of the pending upload with their members and removes the upload.
        /// </summary>
        /// <param name="batchId">The pending upload the user reviewed.</param>
        /// <returns>The outcome and the counts.</returns>
        Task<FamilyImportCommitResult> ConfirmAsync(int batchId);

        /// <summary>
        /// Removes the pending families and members upload of the parish.
        /// </summary>
        /// <returns>1 when an upload was removed, 0 when nothing was pending.</returns>
        Task<int> DiscardAsync();
    }
}
