namespace CatholicConnect.DPCommon.Application.Contracts.CongregationMember
{
    /// <summary>
    /// Business operations of the members of a congregation present in a diocese (Members tab and Member Details page of both menus). Every method takes the type of the
    /// calling menu; the scope is the signed-in user's diocese.
    /// </summary>
    public interface ICongregationMemberService
    {
        /// <summary>
        /// Returns one page of the members of a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(CongregationType type, CongregationMemberQueryDTO query);

        /// <summary>
        /// Returns one member with the person summary.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the member.</returns>
        Task<ResultArgs> GetByIdAsync(CongregationType type, int id);

        /// <summary>
        /// Returns the persons of the diocese and type who can become members.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The search text.</param>
        /// <returns>ResultArgs containing the persons.</returns>
        Task<ResultArgs> GetPersonOptionsAsync(CongregationType type, CongregationMemberPersonQueryDTO query);

        /// <summary>
        /// Adds an existing person to a presence as a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence, the person and the member fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(CongregationType type, CongregationMemberDTO input);

        /// <summary>
        /// Updates the member fields of a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(CongregationType type, CongregationMemberUpdateDTO input);

        /// <summary>
        /// Unlinks a member from its congregation.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(CongregationType type, int id);
    }
}
