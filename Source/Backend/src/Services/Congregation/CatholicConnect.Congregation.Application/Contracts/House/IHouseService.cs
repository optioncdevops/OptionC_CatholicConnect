namespace CatholicConnect.Congregation.Application.Contracts.House
{
    /// <summary>
    /// The houses of the Congregation portal: the house picker (RC6) and the house pages (RC7: list, one house, add, update, delete).
    /// </summary>
    public interface IHouseService
    {
        #region GET Methods

        /// <summary>
        /// Returns the house types, the houses in scope and the parishes of a presence's diocese.
        /// </summary>
        /// <param name="query">The optional presence and parish name prefix.</param>
        /// <returns>ResultArgs containing a HouseOptionsResult.</returns>
        Task<ResultArgs> GetHouseOptionsAsync(HouseOptionQueryDTO query);

        /// <summary>
        /// Returns one page of the houses in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort, presence and active values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetHouseListAsync(HouseQueryDTO query);

        /// <summary>
        /// Returns one house in the token's scope.
        /// </summary>
        /// <param name="id">The house identifier.</param>
        /// <returns>ResultArgs containing the house.</returns>
        Task<ResultArgs> GetHouseByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a house to a presence in the token's scope.
        /// </summary>
        /// <param name="input">The presence and the house fields.</param>
        /// <returns>ResultArgs with the new id.</returns>
        Task<ResultArgs> AddHouseAsync(CongregationHouseDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a house in the token's scope.
        /// </summary>
        /// <param name="input">The house and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateHouseAsync(CongregationHouseUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a house in the token's scope.
        /// </summary>
        /// <param name="id">The house identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteHouseAsync(int id);

        #endregion DELETE Methods
    }
}
