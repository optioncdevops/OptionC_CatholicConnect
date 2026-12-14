namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the staff liturgical days of the Parish microservice (Prayer Content, feature 132).
    /// </summary>
    public interface ILiturgicalDayService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish's own liturgical days.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of LiturgicalDayListResult.</returns>
        Task<ResultArgs> GetLiturgicalDaysAsync(LiturgicalDayQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the liturgical days.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with 201 (added), 200 (changed), 404 or 409.</returns>
        Task<ResultArgs> SaveLiturgicalDayAsync(LiturgicalDayDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the liturgical days.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> DeleteLiturgicalDayAsync(int id);

        #endregion DELETE Methods
    }
}
