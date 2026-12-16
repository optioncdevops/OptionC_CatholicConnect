namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data access contract of the member prayer wall of the Parish microservice (Parish.usp_PrayerWall_Manage). The parish and the user are the token's.
    /// </summary>
    public interface IPrayerWallRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the intentions on the wall and the total count.
        /// </summary>
        /// <param name="query">The paging and the category filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PrayerWallItemResult>> GetWallAsync(PrayerWallQueryDTO query);

        /// <summary>
        /// Reads the figures above the wall.
        /// </summary>
        /// <returns>The intention, prayer and prayer chain counts.</returns>
        Task<PrayerWallSummaryResult> GetSummaryAsync();

        /// <summary>
        /// Reads one page of the caller's own prayer requests and the total count.
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MyPrayerRequestResult>> GetMineAsync(PrayerMineQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a prayer request of the caller.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <param name="status">The first status of the request: Active, or PendingApproval for a wall request that the parish office must approve.</param>
        /// <returns>The new identifier in Result.</returns>
        Task<PrayerSaveResult> AddAsync(PrayerWallRequestDTO input, PrayerStatus status);

        /// <summary>
        /// Records that the caller prayed for a request on the wall.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <returns>The outcome in Result.</returns>
        Task<PrayerSaveResult> PrayAsync(int id);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Closes an active request of the caller.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <returns>The outcome in Result.</returns>
        Task<PrayerSaveResult> CloseAsync(int id);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a request of the caller (soft delete).
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <returns>The outcome in Result: 1 deleted, 0 not found.</returns>
        Task<PrayerSaveResult> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
