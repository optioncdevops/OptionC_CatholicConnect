namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationMember
{
    /// <summary>
    /// Data access of the members of a congregation present in a diocese (dbo.usp_CongregationMember_Manage). Every call is limited to the signed-in user's diocese and to
    /// the type of the calling menu; a member or presence of another diocese or type is not found.
    /// </summary>
    public interface ICongregationMemberRepository
    {
        /// <summary>
        /// Reads one page of the members of a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and status filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationMemberListResult>> GetListAsync(CongregationType type, CongregationMemberQueryDTO query);

        /// <summary>
        /// Reads one member with the person summary.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member, or null.</returns>
        Task<CongregationMemberDetailResult?> GetByIdAsync(CongregationType type, int id);

        /// <summary>
        /// Reads the persons of the diocese and type who are not yet members of a congregation.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The search text.</param>
        /// <returns>At most CongregationLimits.PersonOptionsMaxRows persons.</returns>
        Task<IReadOnlyList<CongregationMemberPersonOptionResult>> GetPersonOptionsAsync(CongregationType type, CongregationMemberPersonQueryDTO query);

        /// <summary>
        /// Adds an existing person to a presence as a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence, the person and the member fields.</param>
        /// <returns>The new identifier, or a CongregationMemberOutcome refusal.</returns>
        Task<int> AddAsync(CongregationType type, CongregationMemberDTO input);

        /// <summary>
        /// Updates the member fields of a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member and its fields.</param>
        /// <returns>1 updated, or a CongregationMemberOutcome refusal.</returns>
        Task<int> UpdateAsync(CongregationType type, CongregationMemberUpdateDTO input);

        /// <summary>
        /// Unlinks (soft delete) a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The member identifier.</param>
        /// <returns>1 deleted, 0 not found.</returns>
        Task<int> DeleteAsync(CongregationType type, int id);
    }
}
