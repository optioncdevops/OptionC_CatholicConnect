namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the staff livestream events of the Parish microservice (Prayer Content, feature 132).
    /// </summary>
    public interface ILivestreamEventService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the livestream events of the caller's parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of LivestreamEventListResult.</returns>
        Task<ResultArgs> GetLivestreamEventsAsync(LivestreamEventQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes livestream events.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with 201 (added), 200 (changed), 404 or 409.</returns>
        Task<ResultArgs> SaveLivestreamEventAsync(LivestreamEventDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the livestream events.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> DeleteLivestreamEventAsync(int id);

        #endregion DELETE Methods
    }
}
