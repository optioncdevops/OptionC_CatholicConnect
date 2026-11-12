namespace CatholicConnect.Parish.Infrastructure.Interfaces.InstitutionMember
{
    /// <summary>
    /// Data access of the office bearers of the institutions of the signed-in user's parish (Parish.usp_InstitutionMember_Manage) and of the person picker
    /// (Parish.usp_Person_Search).
    /// </summary>
    public interface IInstitutionMemberRepository
    {
        /// <summary>
        /// Reads the office bearers of one institution of the parish.
        /// </summary>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The office bearers (empty for an institution of another parish).</returns>
        Task<List<InstitutionMemberResult>> GetMembersAsync(int institutionId);

        /// <summary>
        /// Reads one office bearer of an institution of the parish.
        /// </summary>
        /// <param name="id">The identifier of the row.</param>
        /// <returns>The office bearer, or null.</returns>
        Task<InstitutionMemberResult?> GetMemberByIdAsync(int id);

        /// <summary>
        /// Reads one page of the people of one kind the parish may choose.
        /// </summary>
        /// <param name="query">The kind, the paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PersonSearchResult>> SearchPeopleAsync(PersonSearchQueryDTO query);

        /// <summary>
        /// Adds an office bearer to an institution of the parish.
        /// </summary>
        /// <param name="input">The dialog values with the institution.</param>
        /// <returns>The outcome.</returns>
        Task<InstitutionMemberSaveResult> AddMemberAsync(InstitutionMemberDTO input);

        /// <summary>
        /// Updates an office bearer of an institution of the parish.
        /// </summary>
        /// <param name="input">The dialog values with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<InstitutionMemberSaveResult> UpdateMemberAsync(InstitutionMemberUpdateDTO input);

        /// <summary>
        /// Removes an office bearer of an institution of the parish.
        /// </summary>
        /// <param name="id">The identifier of the row.</param>
        /// <returns>The outcome.</returns>
        Task<InstitutionMemberSaveResult> DeleteMemberAsync(int id);
    }
}
