namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the member prayer wall of the Parish microservice. The parish and the user are the token's; every method answers a ResultArgs.
    /// </summary>
    public interface IPrayerWallService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the intentions on the wall.
        /// </summary>
        /// <param name="query">The paging and the category filter.</param>
        /// <returns>A ResultArgs holding a PagedResult of PrayerWallItemResult.</returns>
        Task<ResultArgs> GetWallAsync(PrayerWallQueryDTO query);

        /// <summary>
        /// Returns the figures above the wall.
        /// </summary>
        /// <returns>A ResultArgs holding a PrayerWallSummaryResult.</returns>
        Task<ResultArgs> GetSummaryAsync();

        /// <summary>
        /// Returns one page of the caller's own prayer requests.
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>A ResultArgs holding a PagedResult of MyPrayerRequestResult.</returns>
        Task<ResultArgs> GetMineAsync(PrayerMineQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a prayer request of the caller.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>A ResultArgs holding the new identifier with status 201.</returns>
        Task<ResultArgs> AddAsync(PrayerWallRequestDTO input);

        /// <summary>
        /// Records that the caller prayed for an intention on the wall.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <returns>A ResultArgs with status 200, 404 or 409.</returns>
        Task<ResultArgs> PrayAsync(int id);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Closes an active request of the caller.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <returns>A ResultArgs with status 200 or 404.</returns>
        Task<ResultArgs> CloseAsync(int id);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a request of the caller.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <returns>A ResultArgs with status 200 or 404.</returns>
        Task<ResultArgs> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
