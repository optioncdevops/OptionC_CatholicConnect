namespace CatholicConnect.Parish.Application.Contracts.BaseCommunity
{
    /// <summary>
    /// Business logic of the base communities of the signed-in user's parish.
    /// </summary>
    public interface IBaseCommunityService
    {
        /// <summary>Returns one page of the base communities.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetBaseCommunitiesAsync(BaseCommunityQueryDTO query);

        /// <summary>Returns one base community.</summary>
        /// <param name="id">The community identifier.</param>
        /// <returns>ResultArgs containing the community.</returns>
        Task<ResultArgs> GetBaseCommunityAsync(int id);

        /// <summary>Returns one page of the live families of a base community.</summary>
        /// <param name="query">The community, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetFamiliesAsync(BaseCommunityFamilyQueryDTO query);

        /// <summary>Returns one page of the members of a base community.</summary>
        /// <param name="query">The community, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMembersAsync(BaseCommunityMemberQueryDTO query);

        /// <summary>Returns the heads of the live families of a base community (the choices of the president).</summary>
        /// <param name="id">The community identifier.</param>
        /// <returns>ResultArgs containing the heads.</returns>
        Task<ResultArgs> GetPresidentsAsync(int id);

        /// <summary>Adds a base community.</summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddBaseCommunityAsync(BaseCommunityDTO input);

        /// <summary>Updates a base community.</summary>
        /// <param name="input">The form with the identifier and the president.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateBaseCommunityAsync(BaseCommunityUpdateDTO input);

        /// <summary>Deletes a base community.</summary>
        /// <param name="id">The community identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteBaseCommunityAsync(int id);
    }
}
