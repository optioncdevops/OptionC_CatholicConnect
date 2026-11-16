namespace CatholicConnect.Parish.Infrastructure.Interfaces.SacramentRequest
{
    /// <summary>
    /// Data access of the register requests of the signed-in user's parish (Parish.usp_SacramentRequest_Manage); the parish and the caller come from UserContextData.
    /// </summary>
    public interface ISacramentRequestRepository
    {
        /// <summary>
        /// Reads one page of the requests of the parish.
        /// </summary>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SacramentRequestResult>> GetListAsync(SacramentRequestQueryDTO query);

        /// <summary>
        /// Reads one page of the caller's own requests in the parish, with the corrected entry of each approved request.
        /// </summary>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MySacramentRequestResult>> GetMyListAsync(SacramentRequestQueryDTO query);

        /// <summary>
        /// Saves a request of the caller about an entry of a register.
        /// </summary>
        /// <param name="kind">The register.</param>
        /// <param name="input">The entry, what is asked and the reason.</param>
        /// <returns>The outcome: the new identifier or a SacramentRequestSaveStatus.</returns>
        Task<SacramentRequestSaveResult> AddAsync(SacramentRequestKind kind, SacramentRequestDTO input);

        /// <summary>
        /// Approves or rejects an open request of the parish.
        /// </summary>
        /// <param name="input">The request and the note.</param>
        /// <param name="state">The decision (approved or rejected).</param>
        /// <returns>The outcome: a SacramentRequestSaveStatus.</returns>
        Task<SacramentRequestSaveResult> DecideAsync(SacramentRequestDecisionDTO input, SacramentRequestState state);
    }
}
