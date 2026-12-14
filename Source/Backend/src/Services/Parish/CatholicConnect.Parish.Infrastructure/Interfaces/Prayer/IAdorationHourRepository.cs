namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the staff adoration hours of the Parish microservice (Prayer Content).
    /// </summary>
    public interface IAdorationHourRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the adoration hours of the caller's parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<AdorationHourListResult>> GetAdorationHoursAsync(AdorationHourQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes adoration hours of the caller's parish.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome in Result.</returns>
        Task<ContentSaveResult> SaveAdorationHourAsync(AdorationHourDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the adoration hours of the caller's parish.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>1 in Result when deleted, 0 when not found.</returns>
        Task<ContentSaveResult> DeleteAdorationHourAsync(int id);

        #endregion DELETE Methods
    }
}
