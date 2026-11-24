namespace CatholicConnect.Congregation.Infrastructure.Interfaces.Work
{
    /// <summary>
    /// Data access of the works of the Congregation portal (Congregation.usp_Work_Manage, script 398), always in the token's scope.
    /// </summary>
    public interface IWorkRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the works in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<WorkListResult>> GetListAsync(WorkQueryDTO query);

        /// <summary>
        /// Reads one work in scope.
        /// </summary>
        /// <param name="id">The work identifier.</param>
        /// <returns>The work, or null when it is not in scope.</returns>
        Task<CongregationWorkDetailResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the work types and the parishes of a presence's diocese.
        /// </summary>
        /// <param name="query">The optional presence and the parish name prefix.</param>
        /// <returns>The options.</returns>
        Task<WorkOptionsResult> GetOptionsAsync(WorkOptionQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a work to a presence in scope.
        /// </summary>
        /// <param name="input">The presence and the work fields.</param>
        /// <returns>The new identifier, or a CongregationWorkOutcome.</returns>
        Task<int> AddAsync(CongregationWorkDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a work in scope.
        /// </summary>
        /// <param name="input">The work and its new fields.</param>
        /// <returns>A CongregationWorkOutcome.</returns>
        Task<int> UpdateAsync(CongregationWorkUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a work in scope (refused with current assignments).
        /// </summary>
        /// <param name="id">The work identifier.</param>
        /// <returns>A CongregationWorkOutcome.</returns>
        Task<int> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
