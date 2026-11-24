namespace CatholicConnect.DPCommon.Application.Contracts.CongregationDocument
{
    /// <summary>
    /// Business operations of the documents of a congregation present in a diocese (Documents tab of the Congregation Details page of both menus). Every method takes the
    /// type of the calling menu; the scope is the signed-in user's diocese. The files live under Doc_BasePath/Congregations/Documents with server-chosen names.
    /// </summary>
    public interface ICongregationDocumentService
    {
        /// <summary>
        /// Returns one page of the documents of a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and type filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(CongregationType type, CongregationDocumentQueryDTO query);

        /// <summary>
        /// Returns the active document types.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <returns>ResultArgs containing the document types.</returns>
        Task<ResultArgs> GetTypeOptionsAsync(CongregationType type);

        /// <summary>
        /// Returns the file of one document.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetFileAsync(CongregationType type, int id);

        /// <summary>
        /// Stores an uploaded document.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The described fields and the file.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(CongregationType type, CongregationDocumentDTO input);

        /// <summary>
        /// Deletes a document and its file.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(CongregationType type, int id);
    }
}
