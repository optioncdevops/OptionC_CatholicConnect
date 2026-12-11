namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the staff novenas of the Parish microservice (Prayer Content, feature 132).
    /// </summary>
    public interface IParishNovenaService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish's own novenas.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of ParishNovenaListResult.</returns>
        Task<ResultArgs> GetParishNovenasAsync(ParishNovenaQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the novenas.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with 201 (added), 200 (changed), 404 or 409.</returns>
        Task<ResultArgs> SaveParishNovenaAsync(ParishNovenaDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the novenas.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> DeleteParishNovenaAsync(int id);

        #endregion DELETE Methods
    }
}
