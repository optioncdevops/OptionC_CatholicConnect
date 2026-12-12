namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the staff reading plans of the Parish microservice (Prayer Content).
    /// </summary>
    public interface IParishReadingPlanRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish's own reading plans.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ParishReadingPlanListResult>> GetParishReadingPlansAsync(ParishReadingPlanQueryDTO query);

        /// <summary>
        /// Reads one reading plan of the caller's parish with its passages.
        /// </summary>
        /// <param name="id">The plan identifier.</param>
        /// <returns>The plan with its passages, or null when it is not in the caller's parish.</returns>
        Task<ParishReadingPlanDetailResult?> GetParishReadingPlanAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the reading plans of the caller's parish.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome in Result.</returns>
        Task<ContentSaveResult> SaveParishReadingPlanAsync(ParishReadingPlanDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the reading plans of the caller's parish.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>1 in Result when deleted, 0 when not found.</returns>
        Task<ContentSaveResult> DeleteParishReadingPlanAsync(int id);

        #endregion DELETE Methods
    }
}
