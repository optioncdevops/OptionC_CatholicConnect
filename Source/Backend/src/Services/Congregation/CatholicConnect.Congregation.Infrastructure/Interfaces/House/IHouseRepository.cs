namespace CatholicConnect.Congregation.Infrastructure.Interfaces.House
{
    /// <summary>
    /// Data access of the houses of the Congregation portal (Congregation.usp_House_Manage, script 393): the scope (congregation, province, Local Superior's house) comes
    /// from the token (UserContextData), never from the request.
    /// </summary>
    public interface IHouseRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the house types, the houses in scope and the parishes of a presence's diocese.
        /// </summary>
        /// <param name="query">The optional presence and parish name prefix.</param>
        /// <returns>The three lists.</returns>
        Task<HouseOptionsResult> GetHouseOptionsAsync(HouseOptionQueryDTO query);

        /// <summary>
        /// Reads one page of the houses in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort, presence and active values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<HouseListResult>> GetListAsync(HouseQueryDTO query);

        /// <summary>
        /// Reads one house in the token's scope.
        /// </summary>
        /// <param name="id">The house identifier.</param>
        /// <returns>The house, or null when it is not in scope.</returns>
        Task<CongregationHouseDetailResult?> GetByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a house to a presence in scope.
        /// </summary>
        /// <param name="input">The presence and the house fields.</param>
        /// <returns>The new identifier, or a CongregationHouseOutcome.</returns>
        Task<int> AddAsync(CongregationHouseDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a house in scope.
        /// </summary>
        /// <param name="input">The house and its new fields.</param>
        /// <returns>A CongregationHouseOutcome.</returns>
        Task<int> UpdateAsync(CongregationHouseUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a house in scope (refused with current residents).
        /// </summary>
        /// <param name="id">The house identifier.</param>
        /// <returns>A CongregationHouseOutcome.</returns>
        Task<int> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
