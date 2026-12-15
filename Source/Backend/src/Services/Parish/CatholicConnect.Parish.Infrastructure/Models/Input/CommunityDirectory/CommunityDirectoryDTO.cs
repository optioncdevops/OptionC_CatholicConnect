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

    /// <summary>
    /// The directory listing choices of the signed-in user's household ("My listing", script 866). The family is the one of the signed-in user, never the
    /// request's. Bound from the JSON body of CommunityDirectoryController.SaveMyDirectoryListing; also the base of CommunityDirectoryListingResult.
    /// </summary>
    public class CommunityDirectoryListingDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether the household is listed in the member directory (off: it does not appear at all).
        /// </summary>
        public bool IsListed { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the first names of the children (sons and daughters) are shown.
        /// </summary>
        public bool ShowChildren { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the home phone is shown.
        /// </summary>
        public bool ShowPhone { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the family e-mail is shown.
        /// </summary>
        public bool ShowEmail { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the street address is shown (the city and state are shown for every listed household).
        /// </summary>
        public bool ShowAddress { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the ministries of the household are shown.
        /// </summary>
        public bool ShowMinistries { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether other users may send the household portal messages from the directory.
        /// </summary>
        public bool AllowMessages { get; set; }
    }

    /// <summary>
    /// The body of an add of a "Who to contact for..." topic (Parish.usp_DirectoryContact_Manage action 1, script 868); the parish and the creator come from the token.
    /// </summary>
    public class DirectoryContactDTO
    {
        /// <summary>
        /// Gets or sets the topic ("Baptism, weddings, funerals"), at most 100 characters, once per parish.
        /// </summary>
        public string Topic { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the person, office or ministry to contact, at most 150 characters.
        /// </summary>
        public string ContactName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the phone number or extension, at most 50 characters, or null.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address, at most 255 characters, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the priest or staff member of the parish a Message icon writes to, or null for no Message icon.
        /// </summary>
        public int? MessageUserId { get; set; }

        /// <summary>
        /// Gets or sets the display order, 0 to 999 (lower first).
        /// </summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// The body of an update of a "Who to contact for..." topic (action 2): the fields of an add and the row.
    /// </summary>
    public class DirectoryContactUpdateDTO: DirectoryContactDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the row.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The body of an "I'm Interested" of the Community Directory (Parish.usp_MinistryInterest_Manage action 1, script 880); the parish and the person come
    /// from the token. Bound from the JSON body of CommunityDirectoryController.ExpressMinistryInterest.
    /// </summary>
    public class MinistryInterestDTO
    {
        /// <summary>
        /// Gets or sets the kind of the ministry: 1 a ministry (association) or 4 a group (community); councils take no interest.
        /// </summary>
        public MinistryKind Kind { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the ministry or group.
        /// </summary>
        public int MinistryId { get; set; }

        /// <summary>
        /// Gets or sets the optional note to the leader ("I'm free on weekday mornings"), at most 1000 characters, or null.
        /// </summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// The key of one "Who to contact for..." topic (actions 3 and 4).
    /// </summary>
    public class DirectoryContactKeyDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the row.
        /// </summary>
        public int Id { get; set; }
    }
}
