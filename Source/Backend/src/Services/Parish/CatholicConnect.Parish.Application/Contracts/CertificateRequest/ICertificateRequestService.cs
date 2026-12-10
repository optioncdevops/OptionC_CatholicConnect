namespace CatholicConnect.Parish.Application.Contracts.CertificateRequest
{
    /// <summary>
    /// Business logic of the certificate requests (phase 16 step C): the member's Certificate Requests page and the parish's Certificate Approvals page.
    /// Every method returns ResultArgs with an explicit status code and a catalog message.
    /// </summary>
    public interface ICertificateRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns the register entries the signed-in member may ask a certificate for.
        /// </summary>
        /// <returns>ResultArgs containing the eligible entries.</returns>
        Task<ResultArgs> GetEntriesAsync();

        /// <summary>
        /// Returns one page of the certificates of the signed-in user's requests.
        /// </summary>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMyItemsAsync(CertificateRequestQueryDTO query);

        /// <summary>
        /// Returns one page of the certificates the signed-in user's parish issues.
        /// </summary>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetParishItemsAsync(CertificateRequestQueryDTO query);

        /// <summary>
        /// Returns the history of a certificate (to its requester or to a staff user of its issuing parish).
        /// </summary>
        /// <param name="itemId">The certificate.</param>
        /// <returns>ResultArgs containing the actions.</returns>
        Task<ResultArgs> GetHistoryAsync(int itemId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a certificate request of the signed-in member.
        /// </summary>
        /// <param name="input">The purpose, the remarks and the certificates.</param>
        /// <returns>ResultArgs with the outcome and the request identifier.</returns>
        Task<ResultArgs> AddRequestAsync(CertificateRequestDTO input);

        /// <summary>
        /// Issues a single-use view ticket for an approved certificate of the signed-in user's request.
        /// </summary>
        /// <param name="input">The certificate.</param>
        /// <returns>ResultArgs with the ticket.</returns>
        Task<ResultArgs> IssueTicketAsync(CertificateItemDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a pending certificate of the signed-in user's request.
        /// </summary>
        /// <param name="input">The certificate.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CancelItemAsync(CertificateItemDTO input);

        /// <summary>
        /// Approves a pending certificate issued by the signed-in user's parish.
        /// </summary>
        /// <param name="input">The certificate and the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ApproveItemAsync(CertificateItemDecisionDTO input);

        /// <summary>
        /// Rejects a pending certificate issued by the signed-in user's parish.
        /// </summary>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RejectItemAsync(CertificateItemReasonDTO input);

        /// <summary>
        /// Reissues a viewed certificate issued by the signed-in user's parish (Admin or Pastor).
        /// </summary>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReissueItemAsync(CertificateItemReasonDTO input);

        /// <summary>
        /// Returns a pending certificate issued by the signed-in user's parish for correction.
        /// </summary>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReturnItemAsync(CertificateItemReasonDTO input);

        /// <summary>
        /// Resubmits a certificate of the signed-in user's request that was returned for correction.
        /// </summary>
        /// <param name="input">The certificate, the corrected purpose and remarks.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ResubmitItemAsync(CertificateResubmitDTO input);

        #endregion PUT Methods
    }
}
