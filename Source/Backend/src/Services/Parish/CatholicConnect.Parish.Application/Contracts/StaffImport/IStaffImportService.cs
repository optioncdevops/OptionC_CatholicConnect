namespace CatholicConnect.Parish.Application.Contracts.StaffImport
{
    /// <summary>
    /// Business operations of the staff Excel import of the signed-in user's parish (phase 4 step D, decision P26): the template, the upload staged and checked
    /// row by row, the review of the pending rows, the confirm that saves the rows without an error, and the discard.
    /// </summary>
    public interface IStaffImportService
    {
        /// <summary>
        /// Builds the staff template with the drop-down lists of the parish.
        /// </summary>
        /// <returns>ResultArgs carrying a FileDownloadResult (.xlsx).</returns>
        Task<ResultArgs> GetTemplateAsync();

        /// <summary>
        /// Returns the pending staff upload of the parish with its counts.
        /// </summary>
        /// <returns>ResultArgs carrying the summary, or null when nothing is pending.</returns>
        Task<ResultArgs> GetSummaryAsync();

        /// <summary>
        /// Returns one page of the pending staff rows with the message of each error.
        /// </summary>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>ResultArgs carrying the page.</returns>
        Task<ResultArgs> GetRowsAsync(ImportRowQueryDTO query);

        /// <summary>
        /// Reads an uploaded staff file and replaces the pending upload of the parish with its rows.
        /// </summary>
        /// <param name="input">The uploaded file.</param>
        /// <returns>ResultArgs carrying the summary of the new pending upload.</returns>
        Task<ResultArgs> UploadAsync(ImportFileDTO input);

        /// <summary>
        /// Saves the rows without an error of the pending staff upload.
        /// </summary>
        /// <param name="input">The pending upload the user reviewed.</param>
        /// <returns>ResultArgs carrying the counts.</returns>
        Task<ResultArgs> ConfirmAsync(ImportConfirmDTO input);

        /// <summary>
        /// Removes the pending staff upload of the parish.
        /// </summary>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DiscardAsync();
    }
}
