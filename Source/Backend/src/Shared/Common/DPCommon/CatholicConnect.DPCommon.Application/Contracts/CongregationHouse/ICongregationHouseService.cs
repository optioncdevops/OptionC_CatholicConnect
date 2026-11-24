namespace CatholicConnect.DPCommon.Application.Contracts.CongregationHouse
{
    /// <summary>
    /// Business operations of the houses of a congregation present in a diocese (Houses tab of the Congregation Details page of both menus). Every method takes the type
    /// of the calling menu; the scope is the signed-in user's diocese.
    /// </summary>
    public interface ICongregationHouseService
    {
        /// <summary>
        /// Returns one page of the houses of a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and active filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(CongregationType type, CongregationHouseQueryDTO query);

        /// <summary>
        /// Returns one house.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The house identifier.</param>
        /// <returns>ResultArgs containing the house.</returns>
        Task<ResultArgs> GetByIdAsync(CongregationType type, int id);

        /// <summary>
        /// Returns the active house types and the active houses of a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="presenceId">The presence.</param>
        /// <returns>ResultArgs containing the two lists.</returns>
        Task<ResultArgs> GetOptionsAsync(CongregationType type, int presenceId);

        /// <summary>
        /// Adds a house to a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence and the house fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(CongregationType type, CongregationHouseDTO input);

        /// <summary>
        /// Updates a house.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The house and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(CongregationType type, CongregationHouseUpdateDTO input);

        /// <summary>
        /// Deletes a house.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The house identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(CongregationType type, int id);
    }
}
