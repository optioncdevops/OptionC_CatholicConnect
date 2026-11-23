namespace CatholicConnect.Congregation.Application.Contracts.Work
{
    /// <summary>
    /// The works of the Congregation portal (RC7, a Provincial): the list, one work, the options, add, update and delete.
    /// </summary>
    public interface IWorkService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the works in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetWorkListAsync(WorkQueryDTO query);

        /// <summary>
        /// Returns one work in the token's scope.
        /// </summary>
        /// <param name="id">The work identifier.</param>
        /// <returns>ResultArgs containing the work.</returns>
        Task<ResultArgs> GetWorkByIdAsync(int id);

        /// <summary>
        /// Returns the work types and the parishes of a presence's diocese.
        /// </summary>
        /// <param name="query">The optional presence and the parish name prefix.</param>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetWorkOptionsAsync(WorkOptionQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a work to a presence in the token's scope.
        /// </summary>
        /// <param name="input">The presence and the work fields.</param>
        /// <returns>ResultArgs with the new id.</returns>
        Task<ResultArgs> AddWorkAsync(CongregationWorkDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a work in the token's scope.
        /// </summary>
        /// <param name="input">The work and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateWorkAsync(CongregationWorkUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a work in the token's scope.
        /// </summary>
        /// <param name="id">The work identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteWorkAsync(int id);

        #endregion DELETE Methods
    }
}
