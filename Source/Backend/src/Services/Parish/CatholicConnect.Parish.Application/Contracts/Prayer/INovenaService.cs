namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the member novenas of the Parish microservice (Prayer page, feature 131). The parish and the user are the token's.
    /// </summary>
    public interface INovenaService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the novenas with the caller's progress.
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>A ResultArgs holding a PagedResult of NovenaResult.</returns>
        Task<ResultArgs> GetNovenasAsync(NovenaQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Joins a novena.
        /// </summary>
        /// <param name="input">The novena, the reminder time and the intention.</param>
        /// <returns>A ResultArgs with 201, or 404 or 409.</returns>
        Task<ResultArgs> JoinAsync(NovenaJoinDTO input);

        /// <summary>
        /// Checks a day of a joined novena off, or takes the check away again.
        /// </summary>
        /// <param name="input">The novena and the day.</param>
        /// <returns>A ResultArgs with 200, or 404 or 422.</returns>
        Task<ResultArgs> CheckDayAsync(NovenaDayDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the reminder time and the intention of a joined novena.
        /// </summary>
        /// <param name="input">The novena, the reminder time and the intention.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> UpdateJoinAsync(NovenaJoinDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Leaves a joined novena.
        /// </summary>
        /// <param name="id">The novena identifier.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> LeaveAsync(int id);

        #endregion DELETE Methods
    }
}
