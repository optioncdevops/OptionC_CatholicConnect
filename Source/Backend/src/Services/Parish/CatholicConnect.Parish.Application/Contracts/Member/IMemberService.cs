namespace CatholicConnect.Parish.Application.Contracts.Member
{
    /// <summary>
    /// Business operations of the Members and Archived Users screens: the lists, one member with its sacraments, the lists of the form, the photo, the add,
    /// update, delete, archive and restore, all for the signed-in user's parish.
    /// </summary>
    public interface IMemberService
    {
        /// <summary>
        /// Returns one page of the live, not archived members of the parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMemberListAsync(MemberQueryDTO query);

        /// <summary>
        /// Returns one page of the archived members of the parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetArchivedListAsync(MemberQueryDTO query);

        /// <summary>
        /// Returns one member of the parish with its sacrament summary.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the member and the sacraments.</returns>
        Task<ResultArgs> GetMemberByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the member form.
        /// </summary>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the photo of a member of the parish as an image file.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetPhotoAsync(int id);

        /// <summary>
        /// Adds a member of the parish, with its photo and its sign-in account when access is given.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddMemberAsync(MemberDTO input);

        /// <summary>
        /// Updates a member of the parish, with a new or removed photo.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMemberAsync(MemberUpdateDTO input);

        /// <summary>
        /// Deletes a member of the parish who is not the head of a family.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMemberAsync(int id);

        /// <summary>
        /// Archives a member of the parish who is not the head of a family.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ArchiveMemberAsync(int id);

        /// <summary>
        /// Restores an archived member of the parish.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RestoreMemberAsync(int id);
    }
}
