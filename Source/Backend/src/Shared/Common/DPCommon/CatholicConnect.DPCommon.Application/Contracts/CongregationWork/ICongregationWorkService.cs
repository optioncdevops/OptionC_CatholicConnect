namespace CatholicConnect.DPCommon.Application.Contracts.CongregationWork
{
    /// <summary>
    /// Business operations of the works of a congregation present in a diocese (Works tab of the Congregation Details page of both menus, phase RC5). Every method takes the type
    /// of the calling menu; the scope is the signed-in user's diocese.
    /// </summary>
    public interface ICongregationWorkService
    {
        /// <summary>
        /// Returns one page of the works of a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort, active and work type filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(CongregationType type, CongregationWorkQueryDTO query);

        /// <summary>
        /// Returns one work.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The work identifier.</param>
        /// <returns>ResultArgs containing the work.</returns>
        Task<ResultArgs> GetByIdAsync(CongregationType type, int id);

        /// <summary>
        /// Returns the active work types and the active works of every congregation in the diocese matching the search.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The prefix of the work name.</param>
        /// <returns>ResultArgs containing the two lists.</returns>
        Task<ResultArgs> GetOptionsAsync(CongregationType type, CongregationWorkOptionsQueryDTO query);

        /// <summary>
        /// Adds a work to a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence and the work fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(CongregationType type, CongregationWorkDTO input);

        /// <summary>
        /// Updates a work.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The work and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(CongregationType type, CongregationWorkUpdateDTO input);

        /// <summary>
        /// Deletes a work.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The work identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(CongregationType type, int id);
    }
}
