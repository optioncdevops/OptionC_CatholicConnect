namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the staff livestream events of the Parish microservice (Prayer Content).
    /// </summary>
    public interface ILivestreamEventRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the livestream events of the caller's parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<LivestreamEventListResult>> GetLivestreamEventsAsync(LivestreamEventQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes livestream events of the caller's parish.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome in Result.</returns>
        Task<ContentSaveResult> SaveLivestreamEventAsync(LivestreamEventDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the livestream events of the caller's parish.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>1 in Result when deleted, 0 when not found.</returns>
        Task<ContentSaveResult> DeleteLivestreamEventAsync(int id);

        #endregion DELETE Methods
    }
}
