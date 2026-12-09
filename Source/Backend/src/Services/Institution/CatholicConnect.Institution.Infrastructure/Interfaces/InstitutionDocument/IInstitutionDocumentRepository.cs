namespace CatholicConnect.Institution.Infrastructure.Interfaces.InstitutionDocument
{
    /// <summary>
    /// Repository interface of the Documents page of the Institution microservice (README section 5.2, Institutions phase IN3).
    /// Repository Responsibility:
    /// - Calls Institution.usp_InstitutionDocument_Manage; the institution and the user come from UserContextData (the token), never from the request.
    /// </summary>
    public interface IInstitutionDocumentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the institution's documents.
        /// </summary>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<InstitutionDocumentResult>> GetListAsync(InstitutionDocumentQueryDTO query);

        /// <summary>
        /// Reads one document of the institution with its notes.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <returns>The document, or null when it is not one of the institution's live documents.</returns>
        Task<InstitutionDocumentDetailResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the stored file of one document of the institution.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <returns>The stored name, the client name and the content type, or null.</returns>
        Task<InstitutionDocumentFileResult?> GetFileAsync(int id);

        /// <summary>
        /// Reads the active document types.
        /// </summary>
        /// <returns>The types.</returns>
        Task<List<InstitutionDocumentTypeResult>> GetTypesAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the row of an uploaded document.
        /// </summary>
        /// <param name="record">The described fields and the stored file.</param>
        /// <returns>The new identifier, or an InstitutionDocumentOutcome refusal (0 or less).</returns>
        Task<int> AddAsync(InstitutionDocumentRecordDTO record);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the described fields of a document.
        /// </summary>
        /// <param name="input">The document and its fields.</param>
        /// <returns>The InstitutionDocumentOutcome.</returns>
        Task<int> UpdateAsync(InstitutionDocumentUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a document and answers its stored file name.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <returns>The outcome and the stored file name.</returns>
        Task<InstitutionDocumentDeleteResult> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
