namespace CatholicConnect.Donor.Infrastructure.Models.Input.Subscription
{
    /// <summary>
    /// Input DTO of Subscribe / Unsubscribe of one of the caller's organisations. The value sent is the new value (the legacy API inverted it).
    /// </summary>
    public class OrganizationSubscriptionDTO
    {
        /// <summary>
        /// Gets or sets the organisation.
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the new subscription value.
        /// </summary>
        public bool IsSubscribed { get; set; }
    }

    /// <summary>
    /// Input DTO of Subscribe / Unsubscribe of a group the caller joined. The value sent is the new value (the legacy API inverted it).
    /// </summary>
    public class GroupSubscriptionDTO
    {
        /// <summary>
        /// Gets or sets the group.
        /// </summary>
        public int GroupId { get; set; }

        /// <summary>
        /// Gets or sets the new subscription value.
        /// </summary>
        public bool IsSubscribed { get; set; }
    }
}
