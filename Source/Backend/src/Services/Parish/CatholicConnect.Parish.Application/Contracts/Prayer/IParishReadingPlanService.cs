namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the staff reading plans of the Parish microservice (Prayer Content, feature 132).
    /// </summary>
    public interface IParishReadingPlanService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish's own reading plans.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of ParishReadingPlanListResult.</returns>
        Task<ResultArgs> GetParishReadingPlansAsync(ParishReadingPlanQueryDTO query);

        /// <summary>
        /// Returns one reading plan of the parish with its passages.
        /// </summary>
        /// <param name="id">The plan identifier.</param>
        /// <returns>A ResultArgs holding a ParishReadingPlanDetailResult, or 404.</returns>
        Task<ResultArgs> GetParishReadingPlanAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the reading plans.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with 201 (added), 200 (changed), 404 or 409.</returns>
        Task<ResultArgs> SaveParishReadingPlanAsync(ParishReadingPlanDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the reading plans.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> DeleteParishReadingPlanAsync(int id);

        #endregion DELETE Methods
    }
}
