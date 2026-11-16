namespace CatholicConnect.Parish.Application.Contracts.FamilyImport
{
    /// <summary>
    /// Business operations of the families and members Excel import of the signed-in user's parish (phase 4 step D, decision P26): the template, the upload
    /// staged and checked row by row (a family is imported whole or not at all), the review of the pending rows, the confirm and the discard.
    /// </summary>
    public interface IFamilyImportService
    {
        /// <summary>
        /// Builds the families and members template with the drop-down lists of the parish.
        /// </summary>
        /// <returns>ResultArgs carrying a FileDownloadResult (.xlsx).</returns>
        Task<ResultArgs> GetTemplateAsync();

        /// <summary>
        /// Returns the pending families and members upload of the parish with its counts.
        /// </summary>
        /// <returns>ResultArgs carrying the summary, or null when nothing is pending.</returns>
        Task<ResultArgs> GetSummaryAsync();

        /// <summary>
        /// Returns one page of the pending family rows with the message of each error.
        /// </summary>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>ResultArgs carrying the page.</returns>
        Task<ResultArgs> GetFamilyRowsAsync(ImportRowQueryDTO query);

        /// <summary>
        /// Returns one page of the pending member rows with the message of each error.
        /// </summary>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>ResultArgs carrying the page.</returns>
        Task<ResultArgs> GetMemberRowsAsync(ImportRowQueryDTO query);

        /// <summary>
        /// Reads an uploaded families and members file and replaces the pending upload of the parish with its rows.
        /// </summary>
        /// <param name="input">The uploaded file.</param>
        /// <returns>ResultArgs carrying the summary of the new pending upload.</returns>
        Task<ResultArgs> UploadAsync(ImportFileDTO input);

        /// <summary>
        /// Saves the families without an error of the pending upload with their members.
        /// </summary>
        /// <param name="input">The pending upload the user reviewed.</param>
        /// <returns>ResultArgs carrying the counts.</returns>
        Task<ResultArgs> ConfirmAsync(ImportConfirmDTO input);

        /// <summary>
        /// Removes the pending families and members upload of the parish.
        /// </summary>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DiscardAsync();
    }
}
