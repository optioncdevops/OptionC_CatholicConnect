namespace CatholicConnect.Parish.Application.Contracts.InstitutionMember
{
    /// <summary>
    /// Business operations of the office bearers of the institutions of the signed-in user's parish and of their person picker.
    /// </summary>
    public interface IInstitutionMemberService
    {
        /// <summary>
        /// Returns the office bearers of one institution of the parish.
        /// </summary>
        /// <param name="institutionId">The institution.</param>
        /// <returns>ResultArgs containing the office bearers.</returns>
        Task<ResultArgs> GetMembersAsync(int institutionId);

        /// <summary>
        /// Returns one office bearer of an institution of the parish.
        /// </summary>
        /// <param name="id">The identifier of the row.</param>
        /// <returns>ResultArgs containing the office bearer.</returns>
        Task<ResultArgs> GetMemberByIdAsync(int id);

        /// <summary>
        /// Returns one page of the people of one kind the parish may choose.
        /// </summary>
        /// <param name="query">The kind, the paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> SearchPeopleAsync(PersonSearchQueryDTO query);

        /// <summary>
        /// Adds an office bearer to an institution of the parish.
        /// </summary>
        /// <param name="input">The dialog values with the institution.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddMemberAsync(InstitutionMemberDTO input);

        /// <summary>
        /// Updates an office bearer of an institution of the parish.
        /// </summary>
        /// <param name="input">The dialog values with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMemberAsync(InstitutionMemberUpdateDTO input);

        /// <summary>
        /// Removes an office bearer of an institution of the parish.
        /// </summary>
        /// <param name="id">The identifier of the row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMemberAsync(int id);
    }
}
