namespace CatholicConnect.Congregation.Infrastructure.Interfaces.Formation
{
    /// <summary>
    /// Data access of the formation of the Congregation portal (Congregation.usp_Formation_Manage, script 395), always in the token's scope.
    /// </summary>
    public interface IFormationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the members in formation in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort, presence and stage values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FormationListResult>> GetListAsync(FormationQueryDTO query);

        /// <summary>
        /// Reads the formation rows of a member in scope.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member with its rows, or null when it is not in scope.</returns>
        Task<CongregationMemberFormationResult?> GetMemberHistoryAsync(int id);

        /// <summary>
        /// Reads the active formation stages of the congregation's type.
        /// </summary>
        /// <returns>The stages.</returns>
        Task<IReadOnlyList<CongregationLookupOptionResult>> GetStageOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes a formation row of a member in scope.
        /// </summary>
        /// <param name="input">The member, the row (null for a new one) and its fields.</param>
        /// <returns>The row identifier, or a FormationOutcome.</returns>
        Task<int> SaveRowAsync(FormationRowDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a formation row of a member in scope.
        /// </summary>
        /// <param name="id">The formation row identifier.</param>
        /// <returns>A FormationOutcome.</returns>
        Task<int> DeleteRowAsync(int id);

        #endregion DELETE Methods
    }
}
