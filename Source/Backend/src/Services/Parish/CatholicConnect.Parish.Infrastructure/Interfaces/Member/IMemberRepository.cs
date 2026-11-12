namespace CatholicConnect.Parish.Infrastructure.Interfaces.Member
{
    /// <summary>
    /// Data access of the Members and Archived Users screens: the lists, one member with its sacraments, the lists of the form, the add, update, delete, archive and
    /// restore, and the photo file name, all for the signed-in user's parish.
    /// </summary>
    public interface IMemberRepository
    {
        /// <summary>
        /// Reads one page of the live, not archived members of the parish (the own family only for a Member).
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MemberBaseResult>> GetMemberListAsync(MemberQueryDTO query);

        /// <summary>
        /// Reads one page of the archived members of the parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ArchivedMemberResult>> GetArchivedListAsync(MemberQueryDTO query);

        /// <summary>
        /// Reads one member of the parish with its sacrament summary.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member and the sacraments, or null.</returns>
        Task<MemberDetailResult?> GetMemberByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the member form.
        /// </summary>
        /// <returns>The lists and the setting.</returns>
        Task<MemberOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the stored photo file name of a member of the parish.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>The file name, or null.</returns>
        Task<string?> GetPhotoFileNameAsync(int id);

        /// <summary>
        /// Adds a member of the parish, with its sign-in account when access is given.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <param name="photoFileName">The name the service stored the photo under, or null.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<MemberSaveResult> AddMemberAsync(MemberDTO input, string? photoFileName);

        /// <summary>
        /// Updates a member of the parish, its sign-in account and its sacraments.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <param name="photoFileName">The name the service stored a new photo under, or null to keep the current one.</param>
        /// <returns>The outcome of the update with the previous photo file name.</returns>
        Task<MemberSaveResult> UpdateMemberAsync(MemberUpdateDTO input, string? photoFileName);

        /// <summary>
        /// Deletes (soft delete) a member of the parish who is not the head of a family.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<MemberSaveResult> DeleteMemberAsync(int id);

        /// <summary>
        /// Archives a member of the parish who is not the head of a family.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome of the archive.</returns>
        Task<MemberSaveResult> ArchiveMemberAsync(int id);

        /// <summary>
        /// Restores an archived member of the parish.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome of the restore.</returns>
        Task<MemberSaveResult> RestoreMemberAsync(int id);
    }
}
