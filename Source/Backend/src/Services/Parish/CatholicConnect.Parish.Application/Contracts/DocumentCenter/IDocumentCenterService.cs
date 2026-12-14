namespace CatholicConnect.Parish.Application.Contracts.DocumentCenter
{
    /// <summary>
    /// Business logic of the Documents Center of the Parish microservice (menu "My Family" > "Documents Center", feature 321): the live documents of the signed-in
    /// user's parish (decision D2), their preview and their download; every answer is a ResultArgs.
    /// </summary>
    public interface IDocumentCenterService
    {
        #region GET Methods

        /// <summary>
        /// Returns the active categories with their live document counts and the featured live documents.
        /// </summary>
        /// <returns>ResultArgs containing the DocumentCenterSummaryResult.</returns>
        Task<ResultArgs> GetSummaryAsync();

        /// <summary>
        /// Returns one page of the live documents of the parish.
        /// </summary>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing a CenterDocumentPageResult (a PagedResult of CenterDocumentResult with the office phone of an empty page).</returns>
        Task<ResultArgs> GetDocumentsAsync(CenterDocumentQueryDTO query);

        /// <summary>
        /// Returns one page of the signed-in user's downloads of the last 90 days.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing a PagedResult of MyDownloadResult.</returns>
        Task<ResultArgs> GetMyDownloadsAsync(MyDownloadQueryDTO query);

        /// <summary>
        /// Returns the file of a live document to show inline, and records the preview.
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <param name="languageId">The language of the file, or null for the default file.</param>
        /// <returns>ResultArgs containing a FileDownloadResult without a file name.</returns>
        Task<ResultArgs> PreviewDocumentAsync(int documentId, int? languageId);

        /// <summary>
        /// Returns the file of a live View And Download document as a download, and records the download.
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <param name="languageId">The language of the file, or null for the default file.</param>
        /// <returns>ResultArgs containing a FileDownloadResult with the original file name.</returns>
        Task<ResultArgs> DownloadDocumentAsync(int documentId, int? languageId);

        /// <summary>
        /// Returns an online form visible to the signed-in user with its active fields (phase DC3).
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <returns>ResultArgs containing the CenterFormResult.</returns>
        Task<ResultArgs> GetFormAsync(int documentId);

        /// <summary>
        /// Returns one page of the signed-in user's own form submissions (phase DC3).
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing a PagedResult of MyFormSubmissionResult.</returns>
        Task<ResultArgs> GetMyFormSubmissionsAsync(MyFormSubmissionQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a live document of the parish to the signed-in user's saved list (the star).
        /// </summary>
        /// <param name="input">The document.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveDocumentAsync(CenterDocumentSaveDTO input);

        /// <summary>
        /// Submits an online form for the signed-in user (phase DC3).
        /// </summary>
        /// <param name="input">The form and the answers.</param>
        /// <returns>ResultArgs containing the new submission identifier.</returns>
        Task<ResultArgs> SubmitFormAsync(CenterFormSubmitDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a document from the signed-in user's saved list.
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UnsaveDocumentAsync(int documentId);

        #endregion DELETE Methods
    }
}
