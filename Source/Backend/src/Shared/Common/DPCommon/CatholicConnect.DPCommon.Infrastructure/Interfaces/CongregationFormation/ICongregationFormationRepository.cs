namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationFormation
{
    /// <summary>
    /// Data access of the formation of the members of a congregation present in a diocese (dbo.usp_CongregationFormation_Manage, read only). Every call is limited to the
    /// signed-in user's diocese and to the type of the calling menu; a presence or member of another diocese or type is not found.
    /// </summary>
    public interface ICongregationFormationRepository
    {
        /// <summary>
        /// Reads one page of the members of a presence who are in formation.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and stage filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationFormationListResult>> GetListAsync(CongregationType type, CongregationFormationQueryDTO query);

        /// <summary>
        /// Reads the formation history of one member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member with the formation rows, or null.</returns>
        Task<CongregationMemberFormationResult?> GetMemberHistoryAsync(CongregationType type, int id);

        /// <summary>
        /// Reads the active formation stages of the type.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The stages ordered by id.</returns>
        Task<IReadOnlyList<CongregationLookupOptionResult>> GetStageOptionsAsync(CongregationType type);
    }
}
