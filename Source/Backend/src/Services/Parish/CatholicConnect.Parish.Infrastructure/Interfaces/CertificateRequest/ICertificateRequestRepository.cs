namespace CatholicConnect.Parish.Infrastructure.Interfaces.CertificateRequest
{
    /// <summary>
    /// Data access of the certificate requests (Parish.usp_CertificateRequest_Manage, script 853): the member's requests and the issuing parish's approvals.
    /// The parish, the user and the role are the signed-in user's (UserContextData).
    /// </summary>
    public interface ICertificateRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the register entries the signed-in member may ask a certificate for (F4, G9), with whether each already has an open request.
        /// </summary>
        /// <returns>The eligible entries.</returns>
        Task<List<CertificateEntryResult>> GetEntriesAsync();

        /// <summary>
        /// Reads one page of the certificates of the signed-in user's requests, with the total count.
        /// </summary>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CertificateItemResult>> GetMyItemsAsync(CertificateRequestQueryDTO query);

        /// <summary>
        /// Reads one page of the certificates the signed-in user's parish issues, with the total count.
        /// </summary>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CertificateItemResult>> GetParishItemsAsync(CertificateRequestQueryDTO query);

        /// <summary>
        /// Reads the history of a certificate of the signed-in user's request or of the signed-in staff user's parish.
        /// </summary>
        /// <param name="itemId">The certificate.</param>
        /// <returns>The actions, latest first; none when the caller may not see it.</returns>
        Task<List<CertificateHistoryResult>> GetHistoryAsync(int itemId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a certificate request of the signed-in member.
        /// </summary>
        /// <param name="input">The purpose, the remarks and the certificates.</param>
        /// <returns>The outcome and the request identifier.</returns>
        Task<CertificateRequestSaveResult> AddRequestAsync(CertificateRequestDTO input);

        /// <summary>
        /// Issues a single-use view ticket for an approved certificate of the signed-in user's request.
        /// </summary>
        /// <param name="itemId">The certificate.</param>
        /// <returns>The outcome, the ticket, the kind and the layout code.</returns>
        Task<CertificateTicketResult> IssueTicketAsync(int itemId);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a pending certificate of the signed-in user's request.
        /// </summary>
        /// <param name="itemId">The certificate.</param>
        /// <returns>The outcome.</returns>
        Task<CertificateRequestSaveResult> CancelItemAsync(int itemId);

        /// <summary>
        /// Approves a pending certificate issued by the signed-in user's parish.
        /// </summary>
        /// <param name="input">The certificate and the optional note.</param>
        /// <returns>The outcome.</returns>
        Task<CertificateRequestSaveResult> ApproveItemAsync(CertificateItemDecisionDTO input);

        /// <summary>
        /// Rejects a pending certificate issued by the signed-in user's parish.
        /// </summary>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<CertificateRequestSaveResult> RejectItemAsync(CertificateItemReasonDTO input);

        /// <summary>
        /// Reissues a viewed certificate issued by the signed-in user's parish (Admin or Pastor only).
        /// </summary>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<CertificateRequestSaveResult> ReissueItemAsync(CertificateItemReasonDTO input);

        /// <summary>
        /// Returns a pending certificate issued by the signed-in user's parish for correction.
        /// </summary>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<CertificateRequestSaveResult> ReturnItemAsync(CertificateItemReasonDTO input);

        /// <summary>
        /// Resubmits a certificate of the signed-in user's request that was returned for correction, with the corrected purpose and remarks.
        /// </summary>
        /// <param name="input">The certificate, the purpose and the remarks.</param>
        /// <returns>The outcome.</returns>
        Task<CertificateRequestSaveResult> ResubmitItemAsync(CertificateResubmitDTO input);

        #endregion PUT Methods
    }
}
