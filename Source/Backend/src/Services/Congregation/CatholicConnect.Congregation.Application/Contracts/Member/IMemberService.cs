namespace CatholicConnect.Congregation.Application.Contracts.Member
{
    /// <summary>
    /// The members of the Congregation portal (RC7): the list, the member with the person, add (creates the religious person, RC18), update, unlink, transfer and its history.
    /// </summary>
    public interface IMemberService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMemberListAsync(MemberQueryDTO query);

        /// <summary>
        /// Returns one member with the religious person.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the member.</returns>
        Task<ResultArgs> GetMemberByIdAsync(int id);

        /// <summary>
        /// Returns the moves of a member between dioceses, newest first.
        /// </summary>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>ResultArgs containing the moves.</returns>
        Task<ResultArgs> GetTransferHistoryAsync(int memberId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates the religious person in the presence's diocese and the membership (RC18).
        /// </summary>
        /// <param name="input">The presence, the person and the membership fields.</param>
        /// <returns>ResultArgs with the new member id.</returns>
        Task<ResultArgs> AddMemberAsync(MemberDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the person and the membership of a member in the token's scope.
        /// </summary>
        /// <param name="input">The member and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMemberAsync(MemberUpdateDTO input);

        /// <summary>
        /// Moves a member to the congregation's presence in another diocese (RC18).
        /// </summary>
        /// <param name="input">The member, the target presence, the day and a note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> TransferMemberAsync(MemberTransferDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unlinks a member in the token's scope.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMemberAsync(int id);

        #endregion DELETE Methods
    }
}
