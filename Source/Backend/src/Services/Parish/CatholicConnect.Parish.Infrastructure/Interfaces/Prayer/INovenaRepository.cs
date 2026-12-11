namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data access contract of the member novenas of the Parish microservice (Parish.usp_Novena_Manage). The parish and the user are the token's.
    /// </summary>
    public interface INovenaRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the novenas with the caller's progress and the total count.
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<NovenaResult>> GetNovenasAsync(NovenaQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Joins a novena with a reminder time and an intention.
        /// </summary>
        /// <param name="input">The novena, the reminder time and the intention.</param>
        /// <returns>The outcome in Result.</returns>
        Task<NovenaSaveResult> JoinAsync(NovenaJoinDTO input);

        /// <summary>
        /// Checks a day of a joined novena off, or takes the check away again.
        /// </summary>
        /// <param name="input">The novena and the day.</param>
        /// <returns>The outcome in Result.</returns>
        Task<NovenaSaveResult> CheckDayAsync(NovenaDayDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the reminder time and the intention of a joined novena.
        /// </summary>
        /// <param name="input">The novena, the reminder time and the intention.</param>
        /// <returns>The outcome in Result.</returns>
        Task<NovenaSaveResult> UpdateJoinAsync(NovenaJoinDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Leaves a joined novena.
        /// </summary>
        /// <param name="id">The novena identifier.</param>
        /// <returns>The outcome in Result.</returns>
        Task<NovenaSaveResult> LeaveAsync(int id);

        #endregion DELETE Methods
    }
}
