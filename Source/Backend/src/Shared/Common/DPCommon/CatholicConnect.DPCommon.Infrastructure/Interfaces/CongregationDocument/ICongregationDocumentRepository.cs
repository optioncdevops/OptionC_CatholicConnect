namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationDocument
{
    /// <summary>
    /// Data access of the documents of a congregation present in a diocese (dbo.usp_CongregationDocument_Manage). Every call is limited to the signed-in user's diocese and
    /// to the type of the calling menu; a document or presence of another diocese or type is not found.
    /// </summary>
    public interface ICongregationDocumentRepository
    {
        /// <summary>
        /// Reads one page of the documents of a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and type filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationDocumentListResult>> GetListAsync(CongregationType type, CongregationDocumentQueryDTO query);

        /// <summary>
        /// Reads the active document types.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The document types.</returns>
        Task<IReadOnlyList<CongregationLookupOptionResult>> GetTypeOptionsAsync(CongregationType type);

        /// <summary>
        /// Reads the stored file of one document.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The document identifier.</param>
        /// <returns>The stored file, or null.</returns>
        Task<CongregationDocumentFileResult?> GetFileAsync(CongregationType type, int id);

        /// <summary>
        /// Stores the row of an uploaded document.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The described fields and the stored file.</param>
        /// <returns>The new identifier, or a CongregationDocumentOutcome refusal.</returns>
        Task<int> AddAsync(CongregationType type, CongregationDocumentRecordDTO input);

        /// <summary>
        /// Deletes (soft delete) a document.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The document identifier.</param>
        /// <returns>The outcome and the stored file name.</returns>
        Task<CongregationDocumentDeleteResult> DeleteAsync(CongregationType type, int id);
    }
}
