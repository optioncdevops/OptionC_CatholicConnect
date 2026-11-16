namespace CatholicConnect.Parish.Infrastructure.Interfaces.SacramentImport
{
    /// <summary>
    /// Data access of the four register imports of the signed-in user's parish (Parish.usp_SacramentImport_Manage); the kind selects the register, the parish and
    /// the caller come from UserContextData.
    /// </summary>
    public interface ISacramentImportRepository
    {
        /// <summary>
        /// Reads the pending upload of the register.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <returns>The pending upload, or null when there is none.</returns>
        Task<SacramentImportSummaryResult?> GetSummaryAsync(SacramentImportKind kind);

        /// <summary>
        /// Reads one page of the pending rows of the register.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <param name="query">The paging, the error filter and the search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SacramentImportRowResult>> GetRowsAsync(SacramentImportKind kind, ImportRowQueryDTO query);

        /// <summary>
        /// Stages the rows of an upload, replacing the pending upload of the register.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <param name="fileName">The name of the uploaded file.</param>
        /// <param name="rows">The rows of the sheet.</param>
        /// <returns>The summary of the new pending upload (BatchId 0 when the parish is gone).</returns>
        Task<SacramentImportSummaryResult> StageAsync(SacramentImportKind kind, string fileName, IReadOnlyList<SacramentImportRowDTO> rows);

        /// <summary>
        /// Saves the rows without an error of the pending upload as register entries.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <param name="batchId">The pending upload.</param>
        /// <returns>The outcome and the counts.</returns>
        Task<SacramentImportCommitResult> ConfirmAsync(SacramentImportKind kind, int batchId);

        /// <summary>
        /// Deletes the pending upload of the register.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <returns>1 when an upload was deleted, else 0.</returns>
        Task<int> DiscardAsync(SacramentImportKind kind);
    }
}
