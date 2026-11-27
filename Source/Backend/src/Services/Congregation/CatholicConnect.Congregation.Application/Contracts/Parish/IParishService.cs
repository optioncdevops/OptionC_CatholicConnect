namespace CatholicConnect.Congregation.Application.Contracts.Parish
{
    /// <summary>
    /// The parish links of the Congregation portal (RC7, a Provincial): the list with the approval, and the proposal of a new link (Pending, RC19).
    /// </summary>
    public interface IParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish links in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetParishListAsync(ParishQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Proposes a parish link of a presence in the token's scope.
        /// </summary>
        /// <param name="input">The presence, the parish, the kind, the start and a note.</param>
        /// <returns>ResultArgs with the new id.</returns>
        Task<ResultArgs> ProposeParishAsync(ParishProposeDTO input);

        #endregion POST Methods
    }
}
