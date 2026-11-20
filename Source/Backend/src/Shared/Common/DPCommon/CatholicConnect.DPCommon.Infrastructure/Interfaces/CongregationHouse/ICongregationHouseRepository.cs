namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationHouse
{
    /// <summary>
    /// Data access of the houses of a congregation present in a diocese (dbo.usp_CongregationHouse_Manage). Every call is limited to the signed-in user's diocese and to
    /// the type of the calling menu; a house or presence of another diocese or type is not found.
    /// </summary>
    public interface ICongregationHouseRepository
    {
        /// <summary>
        /// Reads one page of the houses of a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and active filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationHouseListResult>> GetListAsync(CongregationType type, CongregationHouseQueryDTO query);

        /// <summary>
        /// Reads one house.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The house identifier.</param>
        /// <returns>The house, or null.</returns>
        Task<CongregationHouseDetailResult?> GetByIdAsync(CongregationType type, int id);

        /// <summary>
        /// Reads the active house types and the active houses of a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="presenceId">The presence.</param>
        /// <returns>The two lists.</returns>
        Task<CongregationHouseOptionsResult> GetOptionsAsync(CongregationType type, int presenceId);

        /// <summary>
        /// Adds a house to a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence and the house fields.</param>
        /// <returns>The new identifier, or a CongregationHouseOutcome refusal.</returns>
        Task<int> AddAsync(CongregationType type, CongregationHouseDTO input);

        /// <summary>
        /// Updates a house.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The house and its fields.</param>
        /// <returns>1 updated, or a CongregationHouseOutcome refusal.</returns>
        Task<int> UpdateAsync(CongregationType type, CongregationHouseUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) a house.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The house identifier.</param>
        /// <returns>1 deleted, 0 not found.</returns>
        Task<int> DeleteAsync(CongregationType type, int id);
    }
}
