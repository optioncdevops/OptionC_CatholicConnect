namespace CatholicConnect.Parish.Infrastructure.Interfaces.MassRequest
{
    /// <summary>
    /// Data-access contract of the mass requests of the Parish microservice (Parish.usp_MassRequest_Manage, script 149). The parish, the caller and the role are
    /// those of UserContextData: a caller of role 10 acts on the own member's requests only.
    /// </summary>
    public interface IMassRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the requests of the parish (role 10: the own requests) and the total count.
        /// </summary>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MassRequestListResult>> GetListAsync(MassRequestQueryDTO query);

        /// <summary>
        /// Reads one request of the parish (role 10: only an own request).
        /// </summary>
        /// <param name="id">The identifier of the request.</param>
        /// <returns>The request, or null when it is not found for the caller.</returns>
        Task<MassRequestResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the churches of the form and, for a caller of role 10, the own member.
        /// </summary>
        /// <returns>The churches and the own member (null for staff); IsMemberView is set by the service.</returns>
        Task<MassRequestOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads one page of the live, active members of the parish a request can be made for, and the total count.
        /// </summary>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MassRequestMemberResult>> SearchMembersAsync(MassRequestMemberQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new request.
        /// </summary>
        /// <param name="input">The request.</param>
        /// <returns>The outcome: the new id, or a refusal code.</returns>
        Task<MassRequestSaveResult> AddAsync(MassRequestDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a request while it is Requested.
        /// </summary>
        /// <param name="input">The request and its identifier.</param>
        /// <returns>The outcome: 1, or a refusal code.</returns>
        Task<MassRequestSaveResult> UpdateAsync(MassRequestUpdateDTO input);

        /// <summary>
        /// Approves or rejects a request while it is Requested.
        /// </summary>
        /// <param name="input">The request with the amount of an approval (MassRequestApproveDTO) or the reason of a rejection (MassRequestRejectDTO).</param>
        /// <param name="status">The decision (Approved or Rejected).</param>
        /// <returns>The outcome with the mail values on success.</returns>
        Task<MassRequestDecisionResult> DecideAsync(MassRequestDecisionDTO input, MassRequestStatus status);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Soft-deletes a request while it is Requested.
        /// </summary>
        /// <param name="id">The identifier of the request.</param>
        /// <returns>The outcome: 1, or a refusal code.</returns>
        Task<MassRequestSaveResult> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
