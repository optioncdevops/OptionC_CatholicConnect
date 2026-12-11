namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the staff prayer requests page of the Parish microservice. The parish and the user are the token's; every method answers a ResultArgs.
    /// </summary>
    public interface IPrayerRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the prayer requests of the parish.
        /// </summary>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>A ResultArgs holding a PagedResult of PrayerRequestListResult.</returns>
        Task<ResultArgs> GetListAsync(PrayerRequestQueryDTO query);

        /// <summary>
        /// Returns one prayer request of the parish.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <returns>A ResultArgs holding a PrayerWallRequestResult, or status 404.</returns>
        Task<ResultArgs> GetByIdAsync(int id);

        /// <summary>
        /// Returns one page of the prayer chain members.
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>A ResultArgs holding a PagedResult of PrayerChainMemberResult.</returns>
        Task<ResultArgs> GetChainAsync(PrayerChainQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a member to the prayer chain.
        /// </summary>
        /// <param name="input">The member.</param>
        /// <returns>A ResultArgs holding the new identifier with status 201, or 409 or 422.</returns>
        Task<ResultArgs> AddChainMemberAsync(PrayerChainMemberDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the status of a prayer request.
        /// </summary>
        /// <param name="input">The request and its new status.</param>
        /// <returns>A ResultArgs with status 200 or 404.</returns>
        Task<ResultArgs> SetStatusAsync(PrayerRequestStatusDTO input);

        /// <summary>
        /// Sets whether a prayer request is included in the Mass intentions.
        /// </summary>
        /// <param name="input">The request and the flag.</param>
        /// <returns>A ResultArgs with status 200 or 404.</returns>
        Task<ResultArgs> SetMassIntentionAsync(PrayerRequestMassIntentionDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a prayer request.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <returns>A ResultArgs with status 200 or 404.</returns>
        Task<ResultArgs> DeleteAsync(int id);

        /// <summary>
        /// Removes a member from the prayer chain.
        /// </summary>
        /// <param name="id">The chain row identifier.</param>
        /// <returns>A ResultArgs with status 200 or 404.</returns>
        Task<ResultArgs> RemoveChainMemberAsync(int id);

        #endregion DELETE Methods
    }
}
