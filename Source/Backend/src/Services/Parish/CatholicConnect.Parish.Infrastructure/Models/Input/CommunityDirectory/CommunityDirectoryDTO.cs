namespace CatholicConnect.Parish.Infrastructure.Models.Input.CommunityDirectory
{
    /// <summary>
    /// Query of the staff list and of the search of the Community Directory: the shared paging, search and sort. The parish is the token's. Bound from the
    /// query string of CommunityDirectoryController.GetCommunityDirectoryStaff and SearchCommunityDirectory.
    /// </summary>
    public class CommunityDirectoryQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of the families list of the Community Directory: the shared paging, search and sort, plus an optional first letter of the family name (the A to Z
    /// buttons). The parish is the token's. Bound from the query string of CommunityDirectoryController.GetCommunityDirectoryFamilies.
    /// </summary>
    public class CommunityDirectoryFamilyQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets one letter A to Z, or null for every family.
        /// </summary>
        public string? Letter { get; set; }
    }

    /// <summary>
    /// Query of the ministry list of the Community Directory: the ministry kind, paging, search and sort. The parish is the token's. Bound from the query string of
    /// CommunityDirectoryController.GetCommunityDirectoryMinistries.
    /// </summary>
    public class CommunityDirectoryMinistryQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the ministry kind: 1 association, 2 council, 4 community.
        /// </summary>
        public MinistryKind Kind { get; set; }
    }
}
