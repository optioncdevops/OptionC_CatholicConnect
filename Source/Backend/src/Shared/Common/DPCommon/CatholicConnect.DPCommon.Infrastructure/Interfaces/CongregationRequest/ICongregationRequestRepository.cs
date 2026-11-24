namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationRequest
{
    /// <summary>
    /// Data access of a diocese's requests for a new congregation (dbo.usp_CongregationRequest_Manage, diocese actions). Every call is limited to the signed-in
    /// user's diocese and to the type of the calling menu.
    /// </summary>
    public interface ICongregationRequestRepository
    {
        /// <summary>
        /// Reads one page of the diocese's requests of the type.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationRequestListResult>> GetListAsync(CongregationType type, CongregationRequestQueryDTO query);

        /// <summary>
        /// Sends a request for a new congregation of the type.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The request.</param>
        /// <returns>The new identifier, or a CongregationRequestOutcome refusal.</returns>
        Task<int> AddAsync(CongregationType type, CongregationRequestDTO input);

        /// <summary>
        /// Withdraws a pending request of the diocese and type.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The request identifier.</param>
        /// <returns>1 withdrawn, 0 not found, -97 not pending.</returns>
        Task<int> WithdrawAsync(CongregationType type, CongregationRequestIdDTO input);
    }
}
