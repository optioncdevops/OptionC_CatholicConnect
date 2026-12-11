namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data access contract of the staff prayer requests page of the Parish microservice (Parish.usp_PrayerRequest_Manage and Parish.usp_PrayerChain_Manage). The parish and the user are the token's.
    /// </summary>
    public interface IPrayerRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the prayer requests of the parish and the total count.
        /// </summary>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PrayerRequestListResult>> GetListAsync(PrayerRequestQueryDTO query);

        /// <summary>
        /// Reads one prayer request of the parish.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <returns>The request, or null.</returns>
        Task<PrayerWallRequestResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads one page of the prayer chain members of the parish and the total count.
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PrayerChainMemberResult>> GetChainAsync(PrayerChainQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a member to the prayer chain.
        /// </summary>
        /// <param name="input">The member.</param>
        /// <returns>The new identifier, or a refusal, in Result.</returns>
        Task<PrayerSaveResult> AddChainMemberAsync(PrayerChainMemberDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the status of a prayer request.
        /// </summary>
        /// <param name="input">The request and its new status.</param>
        /// <returns>The outcome in Result.</returns>
        Task<PrayerSaveResult> SetStatusAsync(PrayerRequestStatusDTO input);

        /// <summary>
        /// Sets whether a prayer request is included in the Mass intentions.
        /// </summary>
        /// <param name="input">The request and the flag.</param>
        /// <returns>The outcome in Result.</returns>
        Task<PrayerSaveResult> SetMassIntentionAsync(PrayerRequestMassIntentionDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a prayer request.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <returns>The outcome in Result.</returns>
        Task<PrayerSaveResult> DeleteAsync(int id);

        /// <summary>
        /// Removes a member from the prayer chain.
        /// </summary>
        /// <param name="id">The chain row identifier.</param>
        /// <returns>The outcome in Result.</returns>
        Task<PrayerSaveResult> RemoveChainMemberAsync(int id);

        #endregion DELETE Methods
    }
}
