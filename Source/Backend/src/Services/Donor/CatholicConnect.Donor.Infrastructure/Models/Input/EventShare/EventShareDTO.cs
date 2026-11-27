namespace CatholicConnect.Donor.Infrastructure.Models.Input.EventShare
{
    /// <summary>
    /// The event a share action names (legacy GetGroupsByEvent and the share panel took the event and the donor from the browser, defect 9);
    /// the caller must be allowed to share it.
    /// </summary>
    public class EventShareKeyDTO
    {
        /// <summary>Gets or sets the event (Donor.Event.EventId).</summary>
        public int EventId { get; set; }
    }

    /// <summary>
    /// Input DTO of a social share link (legacy GetEncryptedLink: an anonymous encryption service of any posted ids, defects 1 and 2): the event
    /// and the channel. The sharer is the token's user, never a field.
    /// </summary>
    public class ShareLinkDTO: EventShareKeyDTO
    {
        /// <summary>Gets or sets the channel: 1 Facebook, 2 Twitter (the legacy Sharedthrough codes).</summary>
        public int Channel { get; set; }
    }

    /// <summary>
    /// Input DTO of an e-mail share (legacy ShareEventsToEmail: an anonymous mail relay with unencoded HTML, defect 2) and of the Admin's Invite
    /// Donors: the event, 1 to 10 distinct addresses and the content; one link per address.
    /// </summary>
    public class ShareEmailDTO: EventShareKeyDTO
    {
        /// <summary>Gets or sets the recipient addresses (1 to 10, distinct, at most 50 characters each).</summary>
        public List<string> Emails { get; set; } = [];

        /// <summary>Gets or sets the content of the message (1 to 100 characters).</summary>
        public string Content { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of a group share (legacy SaveSharedEventsViaGroup: a GET with a JSON string, no membership or organisation check, defects 10 and
    /// 12): the event, the groups and an optional description.
    /// </summary>
    public class ShareGroupsDTO: EventShareKeyDTO
    {
        /// <summary>Gets or sets the groups (1 to 50 distinct joined groups of the caller in the event's organisation).</summary>
        public List<int> GroupIds { get; set; } = [];

        /// <summary>Gets or sets the description of the share (at most 500 characters), or null.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// The share token a resolve or an accept names (sent in the body, so it never appears in a URL that is logged).
    /// </summary>
    public class ShareTokenDTO
    {
        /// <summary>Gets or sets the token of the link /share/{token}.</summary>
        public string Token { get; set; } = string.Empty;
    }

    /// <summary>
    /// Query DTO of the Shared Events of the caller's groups (legacy GetSharedEventsByGroup with the donor from the browser): paging, search (event
    /// name prefix), sort (shared, the default, newest first; event; group) and an optional group.
    /// </summary>
    public class GroupSharedEventQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets one group of the caller to list, or null for all his joined groups.</summary>
        public int? GroupId { get; set; }
    }

    /// <summary>
    /// One link to create: the SHA-256 hash of its token (hexadecimal) and the recipient of an e-mail share. Built by the service; the token
    /// itself is never stored.
    /// </summary>
    public class ShareLinkRowDTO
    {
        /// <summary>Gets or sets the SHA-256 hash of the token as 64 hexadecimal characters.</summary>
        public string TokenHash { get; set; } = string.Empty;

        /// <summary>Gets or sets the recipient of an e-mail share, or null.</summary>
        public string? RecipientEmail { get; set; }
    }

    /// <summary>
    /// The links of one share to store (Donor.usp_EventShare_Manage ActionId 1), built by the service from a ShareLinkDTO or a ShareEmailDTO.
    /// </summary>
    public class ShareLinkSaveDTO: EventShareKeyDTO
    {
        /// <summary>Gets or sets the channel: 1 Facebook, 2 Twitter, 3 Email.</summary>
        public int Channel { get; set; }

        /// <summary>Gets or sets the links (one for a social share, one per address for an e-mail share).</summary>
        public List<ShareLinkRowDTO> Links { get; set; } = [];
    }
}
