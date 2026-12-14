namespace CatholicConnect.Parish.Application.Contracts.DocumentForm
{
    /// <summary>
    /// Business logic of the online forms of the Document Library of the Parish microservice (phase DC3, feature 320): the fields of a form and its
    /// submissions, for the Parish Admin and the Pastor only (decision D1); every answer is a ResultArgs.
    /// </summary>
    public interface IDocumentFormService
    {
        #region GET Methods

        /// <summary>
        /// Returns an Online Form document of the parish with every field.
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <returns>ResultArgs containing the DocumentFormResult.</returns>
        Task<ResultArgs> GetFormAsync(int documentId);

        /// <summary>
        /// Returns one page of the submissions of an online form of the parish.
        /// </summary>
        /// <param name="query">The form, the status filter and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing a PagedResult of DocumentFormSubmissionListResult.</returns>
        Task<ResultArgs> GetSubmissionsAsync(DocumentFormSubmissionQueryDTO query);

        /// <summary>
        /// Returns one submission of the parish with its answers.
        /// </summary>
        /// <param name="id">The submission.</param>
        /// <returns>ResultArgs containing the DocumentFormSubmissionResult.</returns>
        Task<ResultArgs> GetSubmissionAsync(int id);

        /// <summary>
        /// Returns the submissions of an online form of the parish as an Excel workbook (one column per field).
        /// </summary>
        /// <param name="query">The form, the status filter, the search and the sort.</param>
        /// <returns>ResultArgs containing the FileDownloadResult.</returns>
        Task<ResultArgs> ExportSubmissionsAsync(DocumentFormSubmissionQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the whole form of an Online Form document of the parish.
        /// </summary>
        /// <param name="input">The form and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveFormAsync(DocumentFormDTO input);

        /// <summary>
        /// Marks one submission of the parish Reviewed.
        /// </summary>
        /// <param name="input">The submission.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReviewSubmissionAsync(DocumentFormReviewDTO input);

        #endregion PUT Methods
    }
}
