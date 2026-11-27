namespace CatholicConnect.Parish.Application.Contracts.Ministry
{
    /// <summary>
    /// Business logic of the councils, associations and communities and their members; every call names the kind the controller fixes.
    /// </summary>
    public interface IMinistryService
    {
        /// <summary>Returns one page of the ministries of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMinistriesAsync(MinistryKind kind, MinistryQueryDTO query);

        /// <summary>Returns one ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>ResultArgs containing the ministry.</returns>
        Task<ResultArgs> GetMinistryAsync(MinistryKind kind, int id);

        /// <summary>Returns the lists of the member dialog.</summary>
        /// <param name="kind">The kind.</param>
        /// <returns>ResultArgs containing the roles and the kinds of person.</returns>
        Task<ResultArgs> GetOptionsAsync(MinistryKind kind);

        /// <summary>Adds a ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddMinistryAsync(MinistryKind kind, MinistryDTO input);

        /// <summary>Updates a ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMinistryAsync(MinistryKind kind, MinistryUpdateDTO input);

        /// <summary>Deletes a ministry of a kind with its members.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMinistryAsync(MinistryKind kind, int id);

        /// <summary>Returns one page of the members of one ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMembersAsync(MinistryKind kind, MinistryMemberQueryDTO query);

        /// <summary>Returns one member of a ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The member row identifier.</param>
        /// <returns>ResultArgs containing the member.</returns>
        Task<ResultArgs> GetMemberAsync(MinistryKind kind, int id);

        /// <summary>Returns one page of the people of one kind the parish may choose as members.</summary>
        /// <param name="query">The kind of person, the paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> SearchPeopleAsync(PersonSearchQueryDTO query);

        /// <summary>Adds a member to a ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The dialog values with the ministry.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddMemberAsync(MinistryKind kind, MinistryMemberDTO input);

        /// <summary>Updates a member of a ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The dialog values with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMemberAsync(MinistryKind kind, MinistryMemberUpdateDTO input);

        /// <summary>Removes a member of a ministry of a kind.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The member row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMemberAsync(MinistryKind kind, int id);
    }
}
