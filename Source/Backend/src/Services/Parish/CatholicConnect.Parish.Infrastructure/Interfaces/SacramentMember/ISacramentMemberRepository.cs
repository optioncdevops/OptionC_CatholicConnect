namespace CatholicConnect.Parish.Infrastructure.Interfaces.SacramentMember
{
    /// <summary>
    /// Data access of the member picker of the sacramental register forms (Parish.usp_Person_Search type 10, Parish.usp_SacramentMember_Get); the parish comes
    /// from UserContextData.
    /// </summary>
    public interface ISacramentMemberRepository
    {
        /// <summary>
        /// Reads one page of the live members of the parish.
        /// </summary>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PersonSearchResult>> SearchMembersAsync(SacramentMemberQueryDTO query);

        /// <summary>
        /// Reads one live member of the parish with the baptism data.
        /// </summary>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>The member, or null when it is not a live member of the parish.</returns>
        Task<SacramentMemberResult?> GetMemberAsync(int memberId);
    }
}
