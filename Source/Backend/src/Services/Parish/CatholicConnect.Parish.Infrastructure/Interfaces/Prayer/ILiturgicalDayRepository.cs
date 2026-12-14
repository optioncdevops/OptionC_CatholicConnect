namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the staff liturgical days of the Parish microservice (Prayer Content).
    /// </summary>
    public interface ILiturgicalDayRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish's own liturgical days.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<LiturgicalDayListResult>> GetLiturgicalDaysAsync(LiturgicalDayQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the liturgical days of the caller's parish.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome in Result.</returns>
        Task<ContentSaveResult> SaveLiturgicalDayAsync(LiturgicalDayDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the liturgical days of the caller's parish.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>1 in Result when deleted, 0 when not found.</returns>
        Task<ContentSaveResult> DeleteLiturgicalDayAsync(int id);

        #endregion DELETE Methods
    }
}
