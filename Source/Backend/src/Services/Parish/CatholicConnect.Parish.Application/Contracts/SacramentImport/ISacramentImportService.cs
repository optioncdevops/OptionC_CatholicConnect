namespace CatholicConnect.Parish.Application.Contracts.SacramentImport
{
    /// <summary>
    /// Business operations of the four register imports of the signed-in user's parish (baptism, holy eucharist, confirmation, matrimony); the kind selects the
    /// register and each thin controller passes its own.
    /// </summary>
    public interface ISacramentImportService
    {
        /// <summary>
        /// Returns the Excel template of the register.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetTemplateAsync(SacramentImportKind kind);

        /// <summary>
        /// Returns the pending upload of the register.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <returns>ResultArgs containing the pending upload, or no data.</returns>
        Task<ResultArgs> GetSummaryAsync(SacramentImportKind kind);

        /// <summary>
        /// Returns one page of the rows of the pending upload with their error messages.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <param name="query">The paging, the error filter and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetRowsAsync(SacramentImportKind kind, ImportRowQueryDTO query);

        /// <summary>
        /// Reads an uploaded workbook, checks its rows and keeps them as the pending upload.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <param name="input">The upload.</param>
        /// <returns>ResultArgs containing the summary of the upload.</returns>
        Task<ResultArgs> UploadAsync(SacramentImportKind kind, ImportFileDTO input);

        /// <summary>
        /// Saves the rows without an error of the pending upload as register entries.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <param name="input">The pending upload.</param>
        /// <returns>ResultArgs with the outcome and the counts.</returns>
        Task<ResultArgs> ConfirmAsync(SacramentImportKind kind, ImportConfirmDTO input);

        /// <summary>
        /// Deletes the pending upload of the register.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DiscardAsync(SacramentImportKind kind);
    }
}
