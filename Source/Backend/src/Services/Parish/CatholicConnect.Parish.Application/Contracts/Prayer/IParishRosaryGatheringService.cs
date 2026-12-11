namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the staff rosary gatherings of the Parish microservice (Prayer Content, feature 132).
    /// </summary>
    public interface IParishRosaryGatheringService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish's own rosary gatherings.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of ParishRosaryGatheringListResult.</returns>
        Task<ResultArgs> GetParishRosaryGatheringsAsync(ParishRosaryGatheringQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the rosary gatherings.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with 201 (added), 200 (changed), 404 or 409.</returns>
        Task<ResultArgs> SaveParishRosaryGatheringAsync(ParishRosaryGatheringDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the rosary gatherings.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> DeleteParishRosaryGatheringAsync(int id);

        #endregion DELETE Methods
    }
}
