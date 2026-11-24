namespace CatholicConnect.Congregation.Infrastructure.Interfaces.Member
{
    /// <summary>
    /// Data access of the members of the Congregation portal (Congregation.usp_Member_Manage, scripts 394 and 402), always in the token's scope.
    /// </summary>
    public interface IMemberRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the members in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort, presence, house and status values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MemberListResult>> GetListAsync(MemberQueryDTO query);

        /// <summary>
        /// Reads one member with the religious person.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member, or null when it is not in scope.</returns>
        Task<MemberResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the moves of a member between dioceses, newest first.
        /// </summary>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>The moves (empty when the member is not in scope).</returns>
        Task<IReadOnlyList<MemberTransferResult>> GetTransferHistoryAsync(int memberId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates the religious person in the presence's diocese and the membership in one transaction.
        /// </summary>
        /// <param name="input">The presence, the person and the membership fields.</param>
        /// <returns>The new member identifier, or a MemberOutcome.</returns>
        Task<int> AddAsync(MemberDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the person and the membership of a member in scope.
        /// </summary>
        /// <param name="input">The member and its new fields.</param>
        /// <returns>A MemberOutcome.</returns>
        Task<int> UpdateAsync(MemberUpdateDTO input);

        /// <summary>
        /// Moves a member to another presence of the congregation (RC18).
        /// </summary>
        /// <param name="input">The member, the target presence, the day and a note.</param>
        /// <returns>A TransferOutcome.</returns>
        Task<int> TransferAsync(MemberTransferDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unlinks a member in scope (the open assignments end; the person row stays).
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>A CongregationMemberOutcome.</returns>
        Task<int> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
