namespace CatholicConnect.Parish.Infrastructure.Models.Input.BaseCommunity
{
    /// <summary>
    /// Input DTO to add a base community: the name, the area covered, the establishment date, the status and the description. The parish is the token's; a new
    /// community has no family, so it has no president yet. Bound from the JSON body of BaseCommunityController.SaveBaseCommunity.
    /// </summary>
    public class BaseCommunityDTO
    {
        /// <summary>Gets or sets the name (required, at most 100 characters, unique in the parish).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the area covered (required, at most 250 characters).</summary>
        public string AreaCovered { get; set; } = string.Empty;

        /// <summary>Gets or sets the establishment date (required, not in the future).</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the community is active (an inactive one is not offered on the family form).</summary>
        public bool IsActive { get; set; } = true;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// Input DTO to update a base community: the same columns, the identifier and the president (the head of one of its families, or null). Bound from the JSON
    /// body of BaseCommunityController.UpdateBaseCommunity.
    /// </summary>
    public class BaseCommunityUpdateDTO: BaseCommunityDTO
    {
        /// <summary>Gets or sets the identifier of the community to update.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the president (Parish.Member.Id of the head of a live family of the community), or null.</summary>
        public int? PresidentMemberId { get; set; }
    }

    /// <summary>
    /// Query of the base communities list: the shared paging, search (prefix of the name) and sort (name, areaCovered, establishedOn, status). Bound from the
    /// query string of BaseCommunityController.GetBaseCommunities.
    /// </summary>
    public class BaseCommunityQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// The base of the queries of one base community: the community and the shared paging, search and sort values.
    /// </summary>
    public class BaseCommunityScopedQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the base community (Parish.BaseCommunity.Id of the parish).</summary>
        public int BaseCommunityId { get; set; }
    }

    /// <summary>
    /// Query of the families of one base community: the community, the shared paging, search (prefix of the family name or code) and sort (name, code, status).
    /// Bound from the query string of BaseCommunityController.GetBaseCommunityFamilies.
    /// </summary>
    public class BaseCommunityFamilyQueryDTO: BaseCommunityScopedQueryDTO
    {
    }

    /// <summary>
    /// Query of the members of one base community: the community, the shared paging, search (prefix of the last or first name) and sort (name, familyName).
    /// Bound from the query string of BaseCommunityController.GetBaseCommunityMembers.
    /// </summary>
    public class BaseCommunityMemberQueryDTO: BaseCommunityScopedQueryDTO
    {
    }
}
