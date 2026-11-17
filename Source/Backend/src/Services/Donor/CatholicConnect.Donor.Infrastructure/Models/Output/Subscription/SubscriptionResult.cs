namespace CatholicConnect.Donor.Infrastructure.Models.Output.Subscription
{
    /// <summary>
    /// The Subscribe page of the signed-in donor (Donor.usp_Subscription_Manage ActionId 1): the organisations and the joined groups.
    /// </summary>
    public class SubscriptionListResult
    {
        /// <summary>
        /// Gets or sets the organisations of the donor (home and accepted memberships).
        /// </summary>
        public List<SubscriptionOrganizationResult> Organizations { get; set; } = [];

        /// <summary>
        /// Gets or sets the groups the donor joined.
        /// </summary>
        public List<SubscriptionGroupResult> Groups { get; set; } = [];
    }

    /// <summary>
    /// One organisation card of the Subscribe page.
    /// </summary>
    public class SubscriptionOrganizationResult
    {
        /// <summary>
        /// Gets or sets the organisation identifier.
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the organisation name.
        /// </summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the organisation has a logo (Subscription/GetLogo answers it).
        /// </summary>
        public bool HasLogo { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the donor is subscribed to the organisation.
        /// </summary>
        public bool IsSubscribed { get; set; }
    }

    /// <summary>
    /// One group card of the Subscribe page.
    /// </summary>
    public class SubscriptionGroupResult
    {
        /// <summary>
        /// Gets or sets the group identifier.
        /// </summary>
        public int GroupId { get; set; }

        /// <summary>
        /// Gets or sets the group name.
        /// </summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the group is a family group (otherwise a friends group).
        /// </summary>
        public bool IsFamilyGroup { get; set; }

        /// <summary>
        /// Gets or sets the purpose of the group.
        /// </summary>
        public string Purpose { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the donor is subscribed to the group.
        /// </summary>
        public bool IsSubscribed { get; set; }
    }

    /// <summary>
    /// The history of an organisation or a group for the donor (Donor.usp_Subscription_Manage ActionId 2 and 3).
    /// </summary>
    public class SubscriptionHistoryResult
    {
        /// <summary>
        /// Gets or sets who referred or invited the donor: "Last, First", "EDV Super Admin" or "-".
        /// </summary>
        public string ReferredBy { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the donor was referred or invited, or null.
        /// </summary>
        public DateTime? ReferredOn { get; set; }

        /// <summary>
        /// Gets or sets when the donor joined, or null.
        /// </summary>
        public DateTime? JoinedOn { get; set; }
    }

    /// <summary>
    /// The outcome of a subscription change (Donor.usp_Subscription_Manage ActionId 4 and 5).
    /// </summary>
    public class SubscriptionSaveResult: OutcomeResult
    {
        /// <summary>
        /// Gets or sets the organisation changed (ActionId 4), else 0.
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the group changed (ActionId 5), else 0.
        /// </summary>
        public int GroupId { get; set; }
    }
}
