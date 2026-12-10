namespace CatholicConnect.Institution.Application.Contracts.InstitutionDocument
{
    /// <summary>
    /// Service contract of the Documents page of the Institution microservice (Institutions phase IN3).
    /// Acts as the business-logic layer between InstitutionDocumentController and IInstitutionDocumentRepository.
    /// Responsibility:
    /// - Lists, reads, uploads, edits, serves and deletes the documents of the token's institution; owns every ResultArgs.
    /// </summary>
    public interface IInstitutionDocumentService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institution's documents.
        /// </summary>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>ResultArgs containing a PagedResult of InstitutionDocumentResult.</returns>
        Task<ResultArgs> GetListAsync(InstitutionDocumentQueryDTO query);

        /// <summary>
        /// Returns one document of the institution with its notes.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs containing an InstitutionDocumentDetailResult.</returns>
        Task<ResultArgs> GetByIdAsync(int id);

        /// <summary>
        /// Returns the active document types.
        /// </summary>
        /// <returns>ResultArgs containing a list of InstitutionDocumentTypeResult.</returns>
        Task<ResultArgs> GetTypesAsync();

        /// <summary>
        /// Returns the file of one document.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetFileAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an uploaded document.
        /// </summary>
        /// <param name="input">The described fields and the file.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(InstitutionDocumentDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the described fields of a document.
        /// </summary>
        /// <param name="input">The document and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(InstitutionDocumentUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a document and its file.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
