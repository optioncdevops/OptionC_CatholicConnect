namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the staff adoration hours of the Parish microservice (Prayer Content, feature 132).
    /// </summary>
    public interface IAdorationHourService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the adoration hours of the caller's parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of AdorationHourListResult.</returns>
        Task<ResultArgs> GetAdorationHoursAsync(AdorationHourQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes adoration hours.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with 201 (added), 200 (changed), 404 or 409.</returns>
        Task<ResultArgs> SaveAdorationHourAsync(AdorationHourDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the adoration hours.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> DeleteAdorationHourAsync(int id);

        #endregion DELETE Methods
    }
}
