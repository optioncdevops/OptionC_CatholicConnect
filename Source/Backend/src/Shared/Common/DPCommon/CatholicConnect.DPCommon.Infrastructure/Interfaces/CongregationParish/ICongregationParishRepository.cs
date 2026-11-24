namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationParish
{
    /// <summary>
    /// Data access of the parish links of a congregation present in a diocese (dbo.usp_CongregationParish_Manage, decision RC13). Every call is limited to the signed-in
    /// user's diocese and to the type of the calling menu; a link or presence of another diocese or type is not found.
    /// </summary>
    public interface ICongregationParishRepository
    {
        /// <summary>
        /// Reads one page of the parish links of a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationParishListResult>> GetListAsync(CongregationType type, CongregationParishQueryDTO query);

        /// <summary>
        /// Reads the parishes of the diocese that match the search text (without those the presence already links, when one is given).
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence and the search text.</param>
        /// <returns>At most CongregationLimits.ParishOptionsMaxRows parishes.</returns>
        Task<IReadOnlyList<CongregationParishOptionResult>> GetParishOptionsAsync(CongregationType type, CongregationParishOptionQueryDTO query);

        /// <summary>
        /// Links a presence to a parish.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence, the parish and the link fields.</param>
        /// <returns>The new identifier, or a CongregationParishOutcome refusal.</returns>
        Task<int> AddAsync(CongregationType type, CongregationParishDTO input);

        /// <summary>
        /// Updates a parish link.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The link and its fields.</param>
        /// <returns>1 updated, or a CongregationParishOutcome refusal.</returns>
        Task<int> UpdateAsync(CongregationType type, CongregationParishUpdateDTO input);

        /// <summary>
        /// Ends a parish link.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The link and its end date.</param>
        /// <returns>1 ended, or a CongregationParishOutcome refusal.</returns>
        Task<int> EndAsync(CongregationType type, CongregationParishEndDTO input);

        /// <summary>
        /// Deletes (soft delete) a parish link.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The link identifier.</param>
        /// <returns>1 deleted, 0 not found.</returns>
        Task<int> DeleteAsync(CongregationType type, int id);
    }
}
