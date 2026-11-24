namespace CatholicConnect.Congregation.Application.Contracts.Formation
{
    /// <summary>
    /// The formation of the Congregation portal (RC7): the members in formation, a member's formation rows, the stages, and the add, change and delete of a row.
    /// </summary>
    public interface IFormationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members in formation in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetFormationListAsync(FormationQueryDTO query);

        /// <summary>
        /// Returns the formation rows of a member in the token's scope.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the member and its rows.</returns>
        Task<ResultArgs> GetMemberFormationAsync(int id);

        /// <summary>
        /// Returns the active formation stages of the congregation's type.
        /// </summary>
        /// <returns>ResultArgs containing the stages.</returns>
        Task<ResultArgs> GetStageOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes a formation row of a member in the token's scope.
        /// </summary>
        /// <param name="input">The member, the row (null for a new one) and its fields.</param>
        /// <returns>ResultArgs with the row id.</returns>
        Task<ResultArgs> SaveMemberFormationAsync(FormationRowDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a formation row of a member in the token's scope.
        /// </summary>
        /// <param name="id">The formation row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMemberFormationAsync(int id);

        #endregion DELETE Methods
    }
}
