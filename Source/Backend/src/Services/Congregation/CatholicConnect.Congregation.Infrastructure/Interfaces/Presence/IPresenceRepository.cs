namespace CatholicConnect.Congregation.Infrastructure.Interfaces.Presence
{
    /// <summary>
    /// Data access of the presences (the dioceses where the congregation is present) of the Congregation portal (Congregation.usp_Portal_Manage actions 2 and 3), in the token's scope.
    /// </summary>
    public interface IPresenceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the presences in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PresenceListResult>> GetPresenceListAsync(PresenceQueryDTO query);

        /// <summary>
        /// Reads one presence in the token's scope.
        /// </summary>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The presence, or null when it is not in scope.</returns>
        Task<PresenceResult?> GetPresenceByIdAsync(int id);

        #endregion GET Methods
    }
}
