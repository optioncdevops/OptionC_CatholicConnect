namespace CatholicConnect.Parish.Infrastructure.Interfaces.Ministry
{
    /// <summary>
    /// Data access of the councils, associations and communities and their members (Parish.usp_Ministry_Manage, Parish.usp_MinistryMember_Manage) for the
    /// signed-in user's parish; every call names the kind.
    /// </summary>
    public interface IMinistryRepository
    {
        /// <summary>Reads one page of the ministries of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MinistryListResult>> GetListAsync(MinistryKind kind, MinistryQueryDTO query);

        /// <summary>Reads one ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>The ministry, or null.</returns>
        Task<MinistryResult?> GetByIdAsync(MinistryKind kind, int id);

        /// <summary>Reads the lists of the member dialog.</summary>
        /// <param name="kind">The kind.</param>
        /// <returns>The roles and the kinds of person.</returns>
        Task<MinistryOptionsResult> GetOptionsAsync(MinistryKind kind);

        /// <summary>Adds a ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<MinistrySaveResult> AddAsync(MinistryKind kind, MinistryDTO input);

        /// <summary>Updates a ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<MinistrySaveResult> UpdateAsync(MinistryKind kind, MinistryUpdateDTO input);

        /// <summary>Deletes (soft delete) a ministry of a kind with its members.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>The outcome.</returns>
        Task<MinistrySaveResult> DeleteAsync(MinistryKind kind, int id);

        /// <summary>Reads one page of the members of one ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MinistryMemberResult>> GetMembersAsync(MinistryKind kind, MinistryMemberQueryDTO query);

        /// <summary>Reads one member of a ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The member row identifier.</param>
        /// <returns>The member, or null.</returns>
        Task<MinistryMemberResult?> GetMemberByIdAsync(MinistryKind kind, int id);

        /// <summary>Adds a member to a ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The dialog values with the ministry.</param>
        /// <returns>The outcome.</returns>
        Task<MinistrySaveResult> AddMemberAsync(MinistryKind kind, MinistryMemberDTO input);

        /// <summary>Updates a member of a ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The dialog values with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<MinistrySaveResult> UpdateMemberAsync(MinistryKind kind, MinistryMemberUpdateDTO input);

        /// <summary>Removes (soft delete) a member of a ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The member row identifier.</param>
        /// <returns>The outcome.</returns>
        Task<MinistrySaveResult> DeleteMemberAsync(MinistryKind kind, int id);
    }
}
