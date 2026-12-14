namespace CatholicConnect.Parish.Infrastructure.Interfaces.DocumentCenter
{
    /// <summary>
    /// Data access of the Documents Center of the Parish microservice (Parish.usp_DocumentCenter_Manage): the live documents of the signed-in user's parish as a
    /// parishioner sees them, the file of one for a preview or a download, and the record of each preview and download. Only Result DTOs leave this layer.
    /// </summary>
    public interface IDocumentCenterRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the active categories with their live document counts and the featured live documents.
        /// </summary>
        /// <returns>The summary.</returns>
        Task<DocumentCenterSummaryResult> GetSummaryAsync();

        /// <summary>
        /// Reads one page of the live documents of the parish, with the saved flag of the signed-in user, and the office phone when the page is empty.
        /// </summary>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page, the total count and, for an empty page, the office phone.</returns>
        Task<CenterDocumentPageResult> GetListAsync(CenterDocumentQueryDTO query);

        /// <summary>
        /// Reads one page of the signed-in user's downloads of the last 90 days.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MyDownloadResult>> GetMyDownloadsAsync(MyDownloadQueryDTO query);

        /// <summary>
        /// Reads the file of a live document for a preview or a download.
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <param name="languageId">The language of the file, or null for the default file.</param>
        /// <param name="activityType">DocumentLimits.ActivityPreview or DocumentLimits.ActivityDownload.</param>
        /// <returns>The outcome and the file, or null when no live document of the parish has a current file in the language.</returns>
        Task<CenterDocumentFileResult?> GetFileAsync(int documentId, int? languageId, byte activityType);

        /// <summary>
        /// Reads an online form visible to the signed-in user with its active fields (phase DC3).
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <returns>The form, or null when it is not a visible online form.</returns>
        Task<CenterFormResult?> GetFormAsync(int documentId);

        /// <summary>
        /// Reads one page of the signed-in user's own form submissions of the parish (phase DC3).
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MyFormSubmissionResult>> GetMyFormSubmissionsAsync(MyFormSubmissionQueryDTO query);

        /// <summary>
        /// Reads the field map of one current file of a visible personalised document and the signed-in user's own data (phase DC3).
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The current file.</param>
        /// <returns>The map and the data (null without a member), or null when the document is not a visible personalised document.</returns>
        Task<DocumentPersonalisationResult?> GetPersonalisationAsync(int documentId, int fileId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a preview or a download of a file by the signed-in user.
        /// </summary>
        /// <param name="file">The file served.</param>
        /// <param name="activityType">DocumentLimits.ActivityPreview or DocumentLimits.ActivityDownload.</param>
        /// <returns>The outcome: 1 recorded, 0 the file is not a file of a live document of the parish.</returns>
        Task<DocumentOutcomeResult> RecordActivityAsync(CenterDocumentFileResult file, byte activityType);

        /// <summary>
        /// Saves (stars) a live document of the parish for the signed-in user.
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <returns>The outcome: 1 saved (or already saved), 0 no live document of the parish.</returns>
        Task<DocumentOutcomeResult> SaveAsync(int documentId);

        /// <summary>
        /// Stores one submission of a visible online form for the signed-in user and notifies the parish staff in the same transaction (phase DC3).
        /// </summary>
        /// <param name="documentId">The form.</param>
        /// <param name="answers">The checked answers.</param>
        /// <param name="notifyTitle">The title of the staff notification.</param>
        /// <returns>The outcome, the new submission and the number of staff notified.</returns>
        Task<CenterFormSubmitResult> SubmitFormAsync(int documentId, IReadOnlyList<DocumentFormAnswerRowDTO> answers, string notifyTitle);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the signed-in user's star of a document of the parish.
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <returns>The outcome: always 1 (idempotent).</returns>
        Task<DocumentOutcomeResult> UnsaveAsync(int documentId);

        #endregion DELETE Methods
    }
}
