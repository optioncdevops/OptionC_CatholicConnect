namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationPresence
{
    /// <summary>
    /// Data access of the congregations present in a diocese (dbo.usp_CongregationPresence_Manage). Every call is limited to the signed-in user's diocese and to the
    /// type of the calling menu; a row of another diocese or type is not found.
    /// </summary>
    public interface ICongregationPresenceRepository
    {
        /// <summary>
        /// Reads one page of the congregations of the type present in the diocese.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationPresenceListResult>> GetListAsync(CongregationType type, CongregationPresenceQueryDTO query);

        /// <summary>
        /// Reads one congregation of the type present in the diocese with the master card and the tab counts.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The presence, or null when it is not one of the diocese and type.</returns>
        Task<CongregationPresenceDetailResult?> GetByIdAsync(CongregationType type, int id);

        /// <summary>
        /// Reads the active congregations of the type present in the diocese for a select.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The presences ordered by congregation name.</returns>
        Task<IReadOnlyList<CongregationPresenceOptionResult>> GetOptionsAsync(CongregationType type);

        /// <summary>
        /// Updates a congregation of the type present in the diocese.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence fields.</param>
        /// <returns>1 updated, or a CongregationPresenceOutcome refusal.</returns>
        Task<int> UpdateAsync(CongregationType type, CongregationPresenceUpdateDTO input);

        /// <summary>
        /// Reads the active congregations of the type not yet present in the diocese whose name or abbreviation starts with the search text.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The search text.</param>
        /// <returns>At most CongregationLimits.MasterOptionsMaxRows congregations.</returns>
        Task<IReadOnlyList<CongregationMasterOptionResult>> GetMasterOptionsAsync(CongregationType type, CongregationMasterQueryDTO query);

        /// <summary>
        /// Reads the active provinces of a congregation of the type.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="congregationId">The congregation of the master.</param>
        /// <returns>The provinces; none for a congregation of the other type.</returns>
        Task<IReadOnlyList<CongregationProvinceOptionResult>> GetProvinceOptionsAsync(CongregationType type, int congregationId);

        /// <summary>
        /// Adds a congregation of the type to the diocese.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The congregation, province and arrival date.</param>
        /// <returns>The new identifier, or a CongregationPresenceOutcome refusal.</returns>
        Task<int> AddAsync(CongregationType type, CongregationPresenceDTO input);

        /// <summary>
        /// Deletes (soft delete) a congregation of the type from the diocese.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The presence identifier.</param>
        /// <returns>1 deleted, 0 not found.</returns>
        Task<int> DeleteAsync(CongregationType type, int id);
    }
}
