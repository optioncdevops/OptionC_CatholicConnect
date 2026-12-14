namespace CatholicConnect.Parish.Infrastructure.Interfaces.DocumentForm
{
    /// <summary>
    /// Data access of the online forms of the Document Library (phase DC3, Parish.usp_DocumentForm_Manage): the fields of a form and its submissions. Every
    /// call is scoped to the signed-in user's parish; only Result DTOs leave this layer.
    /// </summary>
    public interface IDocumentFormRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an Online Form document of the parish with every field.
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <returns>The form, or null when it is not an online form of the parish.</returns>
        Task<DocumentFormResult?> GetFormAsync(int documentId);

        /// <summary>
        /// Reads one page of the submissions of an online form of the parish.
        /// </summary>
        /// <param name="query">The form, the status filter and the paging, search and sort values.</param>
        /// <returns>The page and the total count, or null when it is not an online form of the parish.</returns>
        Task<PagedResult<DocumentFormSubmissionListResult>?> GetSubmissionListAsync(DocumentFormSubmissionQueryDTO query);

        /// <summary>
        /// Reads one submission of the parish with its answers.
        /// </summary>
        /// <param name="id">The submission.</param>
        /// <returns>The submission, or null.</returns>
        Task<DocumentFormSubmissionResult?> GetSubmissionAsync(int id);

        /// <summary>
        /// Reads the export rows of the submissions of an online form of the parish (the query's page size is the export limit).
        /// </summary>
        /// <param name="query">The form, the status filter and the paging, search and sort values.</param>
        /// <returns>The form, its columns, the rows, the total count and the answers, or null when it is not an online form of the parish.</returns>
        Task<DocumentFormExportResult?> GetExportAsync(DocumentFormSubmissionQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the whole form of an Online Form document of the parish.
        /// </summary>
        /// <param name="input">The form and its fields.</param>
        /// <returns>The outcome: a DocumentFormStatus.</returns>
        Task<DocumentOutcomeResult> SaveFieldsAsync(DocumentFormDTO input);

        /// <summary>
        /// Marks one submission of the parish Reviewed.
        /// </summary>
        /// <param name="id">The submission.</param>
        /// <returns>The outcome: 1 or 0.</returns>
        Task<DocumentOutcomeResult> ReviewAsync(int id);

        #endregion PUT Methods
    }
}
