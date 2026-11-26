namespace CatholicConnect.Parish.Infrastructure.Interfaces.BaseCommunity
{
    /// <summary>
    /// Data access of the base communities (Parish.usp_BaseCommunity_Manage) for the signed-in user's parish.
    /// </summary>
    public interface IBaseCommunityRepository
    {
        /// <summary>Reads one page of the base communities.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<BaseCommunityListResult>> GetListAsync(BaseCommunityQueryDTO query);

        /// <summary>Reads one base community.</summary>
        /// <param name="id">The community identifier.</param>
        /// <returns>The community, or null.</returns>
        Task<BaseCommunityResult?> GetByIdAsync(int id);

        /// <summary>Reads one page of the live families of a base community.</summary>
        /// <param name="query">The community, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<BaseCommunityFamilyResult>> GetFamiliesAsync(BaseCommunityFamilyQueryDTO query);

        /// <summary>Reads one page of the members of a base community.</summary>
        /// <param name="query">The community, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<BaseCommunityMemberResult>> GetMembersAsync(BaseCommunityMemberQueryDTO query);

        /// <summary>Reads the heads of the live families of a base community (the choices of the president).</summary>
        /// <param name="id">The community identifier.</param>
        /// <returns>The heads with their family names.</returns>
        Task<List<PersonSearchResult>> GetPresidentsAsync(int id);

        /// <summary>Adds a base community.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<BaseCommunitySaveResult> AddAsync(BaseCommunityDTO input);

        /// <summary>Updates a base community.</summary>
        /// <param name="input">The form with the identifier and the president.</param>
        /// <returns>The outcome.</returns>
        Task<BaseCommunitySaveResult> UpdateAsync(BaseCommunityUpdateDTO input);

        /// <summary>Deletes (soft delete) a base community.</summary>
        /// <param name="id">The community identifier.</param>
        /// <returns>The outcome.</returns>
        Task<BaseCommunitySaveResult> DeleteAsync(int id);
    }
}
