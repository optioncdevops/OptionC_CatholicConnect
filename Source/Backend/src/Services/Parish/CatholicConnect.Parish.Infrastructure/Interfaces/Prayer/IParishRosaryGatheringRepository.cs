namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the staff rosary gatherings of the Parish microservice (Prayer Content).
    /// </summary>
    public interface IParishRosaryGatheringRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish's own rosary gatherings.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ParishRosaryGatheringListResult>> GetParishRosaryGatheringsAsync(ParishRosaryGatheringQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the rosary gatherings of the caller's parish.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome in Result.</returns>
        Task<ContentSaveResult> SaveParishRosaryGatheringAsync(ParishRosaryGatheringDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the rosary gatherings of the caller's parish.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>1 in Result when deleted, 0 when not found.</returns>
        Task<ContentSaveResult> DeleteParishRosaryGatheringAsync(int id);

        #endregion DELETE Methods
    }
}
