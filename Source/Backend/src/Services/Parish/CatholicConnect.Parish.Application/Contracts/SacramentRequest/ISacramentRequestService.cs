namespace CatholicConnect.Parish.Application.Contracts.SacramentRequest
{
    /// <summary>
    /// Business logic of the register requests: a user asks for a certificate or a correction of a register entry, the pastor approves or rejects it.
    /// </summary>
    public interface ISacramentRequestService
    {
        /// <summary>
        /// Returns one page of the requests of the parish.
        /// </summary>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetRequestsAsync(SacramentRequestQueryDTO query);

        /// <summary>
        /// Returns one page of the signed-in user's own requests with the decision and the corrected entry.
        /// </summary>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMyRequestsAsync(SacramentRequestQueryDTO query);

        /// <summary>
        /// Saves a request of the caller about an entry of a register.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <param name="input">The entry, what is asked and the reason.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddRequestAsync(SacramentRequestKind kind, SacramentRequestDTO input);

        /// <summary>
        /// Approves an open request.
        /// </summary>
        /// <param name="input">The request and an optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ApproveAsync(SacramentRequestDecisionDTO input);

        /// <summary>
        /// Rejects an open request.
        /// </summary>
        /// <param name="input">The request and the reason of the rejection.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RejectAsync(SacramentRequestRejectDTO input);
    }
}
