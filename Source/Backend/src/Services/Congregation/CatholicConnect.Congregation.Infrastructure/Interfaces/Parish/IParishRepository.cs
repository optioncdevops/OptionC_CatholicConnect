namespace CatholicConnect.Congregation.Infrastructure.Interfaces.Parish
{
    /// <summary>
    /// Data access of the parish links of the Congregation portal (Congregation.usp_Parish_Manage, script 399), always in the token's scope.
    /// </summary>
    public interface IParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish links in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ParishResult>> GetListAsync(ParishQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Proposes a parish link of a presence in scope (Pending).
        /// </summary>
        /// <param name="input">The presence, the parish, the kind, the start and a note.</param>
        /// <returns>The new identifier, or a CongregationParishOutcome.</returns>
        Task<int> ProposeAsync(ParishProposeDTO input);

        #endregion POST Methods
    }
}
