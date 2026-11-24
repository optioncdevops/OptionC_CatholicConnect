namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationWork
{
    /// <summary>
    /// Data access of the works of a congregation present in a diocese (dbo.usp_CongregationWork_Manage). Every call is limited to the signed-in user's diocese and to the
    /// type of the calling menu; a work or presence of another diocese or type is not found.
    /// </summary>
    public interface ICongregationWorkRepository
    {
        /// <summary>
        /// Reads one page of the works of a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort, active and work type filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationWorkListResult>> GetListAsync(CongregationType type, CongregationWorkQueryDTO query);

        /// <summary>
        /// Reads one work.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The work identifier.</param>
        /// <returns>The work, or null.</returns>
        Task<CongregationWorkDetailResult?> GetByIdAsync(CongregationType type, int id);

        /// <summary>
        /// Reads the active work types and the active works of every congregation in the diocese matching the search.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The prefix of the work name.</param>
        /// <returns>The two lists.</returns>
        Task<CongregationWorkOptionsResult> GetOptionsAsync(CongregationType type, CongregationWorkOptionsQueryDTO query);

        /// <summary>
        /// Adds a work to a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence and the work fields.</param>
        /// <returns>The new identifier, or a CongregationWorkOutcome refusal.</returns>
        Task<int> AddAsync(CongregationType type, CongregationWorkDTO input);

        /// <summary>
        /// Updates a work.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The work and its fields.</param>
        /// <returns>1 updated, or a CongregationWorkOutcome refusal.</returns>
        Task<int> UpdateAsync(CongregationType type, CongregationWorkUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) a work.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The work identifier.</param>
        /// <returns>1 deleted, 0 not found, -4 the work has current assignments.</returns>
        Task<int> DeleteAsync(CongregationType type, int id);
    }
}
