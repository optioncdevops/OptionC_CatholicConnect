namespace CatholicConnect.DPCommon.Application.Contracts.CongregationRequest
{
    /// <summary>
    /// Business operations of a diocese's requests for a new congregation (My Requests tab of the Religious Men and Women Congregations menus). Every method takes
    /// the type of the calling menu; the scope is the signed-in user's diocese.
    /// </summary>
    public interface ICongregationRequestService
    {
        /// <summary>
        /// Returns one page of the diocese's requests of the type.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(CongregationType type, CongregationRequestQueryDTO query);

        /// <summary>
        /// Sends a request for a new congregation of the type.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(CongregationType type, CongregationRequestDTO input);

        /// <summary>
        /// Withdraws a pending request of the diocese and type.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The request identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> WithdrawAsync(CongregationType type, CongregationRequestIdDTO input);
    }
}
