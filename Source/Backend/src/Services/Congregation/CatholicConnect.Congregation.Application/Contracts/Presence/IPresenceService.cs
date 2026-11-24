namespace CatholicConnect.Congregation.Application.Contracts.Presence
{
    /// <summary>
    /// The presences (dioceses) of the Congregation portal, read only.
    /// </summary>
    public interface IPresenceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the presences in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetPresenceListAsync(PresenceQueryDTO query);

        /// <summary>
        /// Returns one presence in the token's scope.
        /// </summary>
        /// <param name="id">The presence identifier.</param>
        /// <returns>ResultArgs containing the presence.</returns>
        Task<ResultArgs> GetPresenceByIdAsync(int id);

        #endregion GET Methods
    }
}
