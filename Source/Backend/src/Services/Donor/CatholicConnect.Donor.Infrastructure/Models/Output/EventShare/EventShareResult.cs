namespace CatholicConnect.Donor.Infrastructure.Models.Output.EventShare
{
    /// <summary>
    /// The answer of a link save (Donor.usp_EventShare_Manage ActionId 1): the outcome, the event and the number of links stored.
    /// </summary>
    public class ShareLinkSaveResult: OutcomeResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the number of links stored (0 when nothing was done).</summary>
        public int LinkCount { get; set; }
    }

    /// <summary>
    /// The answer of a social share: the event, the channel and the token of the link /share/{token} (given only to the sharer who created it).
    /// </summary>
    public class ShareLinkResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the channel: 1 Facebook, 2 Twitter.</summary>
        public int Channel { get; set; }

        /// <summary>Gets or sets the token of the link.</summary>
        public string Token { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of an anonymous resolve (ActionId 2): the event name and the organisation name only.
    /// </summary>
    public class ShareResolveResult
    {
        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the organisation name.</summary>
        public string OrganizationName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of an accept (ActionId 3): the outcome, the event to open, and whether the caller joined the organisation or was referred now.
    /// </summary>
    public class ShareAcceptResult: OutcomeResult
    {
        /// <summary>Gets or sets the event of the link (0 when the link is not valid).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller became an accepted member of the event's organisation now.</summary>
        public bool IsJoined { get; set; }

        /// <summary>Gets or sets a value indicating whether a referral row was written now (false for the sharer or an earlier referral).</summary>
        public bool IsReferred { get; set; }
    }

    /// <summary>
    /// The group picker of a group share (ActionId 4): the event and the caller's joined groups of its organisation without the event.
    /// </summary>
    public class ShareGroupPickerResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the groups, family groups first, then by name.</summary>
        public List<PledgeFormGroupResult> Groups { get; set; } = [];
    }

    /// <summary>
    /// One group of a group share answer (ActionId 5): the group and whether the event was shared there now (false = it already was).
    /// </summary>
    public class ShareGroupRowResult
    {
        /// <summary>Gets or sets the group.</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the event was shared in the group now.</summary>
        public bool IsShared { get; set; }
    }

    /// <summary>
    /// The answer of a group share (ActionId 5): the outcome and one row per group.
    /// </summary>
    public class ShareGroupsSaveResult: OutcomeResult
    {
        /// <summary>Gets or sets the rows, by group name (empty unless the outcome is Done).</summary>
        public List<ShareGroupRowResult> Rows { get; set; } = [];
    }

    /// <summary>
    /// One row of Shared Events (ActionId 6): the group, the event, who shared it and when.
    /// </summary>
    public class GroupSharedEventResult
    {
        /// <summary>Gets or sets the group.</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the group is a family group.</summary>
        public bool IsFamilyGroup { get; set; }

        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the event description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the sharer's name ("First Last"), or null when the account no longer exists.</summary>
        public string? SharedByName { get; set; }

        /// <summary>Gets or sets when the event was shared, or null (legacy rows).</summary>
        public DateTime? SharedOn { get; set; }

        /// <summary>Gets or sets the description of the share, or null.</summary>
        public string? ShareDescription { get; set; }
    }
}
