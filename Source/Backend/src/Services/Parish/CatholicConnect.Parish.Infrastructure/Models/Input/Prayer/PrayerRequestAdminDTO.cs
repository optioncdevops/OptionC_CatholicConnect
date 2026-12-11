namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The paging, search, sort and filters of the staff list of prayer requests.
    /// </summary>
    public class PrayerRequestQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the audience filter, or null for every audience.</summary>
        public PrayerAudience? Audience { get; set; }

        /// <summary>Gets or sets the category filter, or null for every category.</summary>
        public PrayerCategory? Category { get; set; }

        /// <summary>Gets or sets the status filter, or null for every status.</summary>
        public PrayerStatus? Status { get; set; }
    }

    /// <summary>
    /// The identifier of a prayer request a staff action changes.
    /// </summary>
    public class PrayerRequestIdDTO
    {
        /// <summary>Gets or sets the prayer request identifier.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The new status of a prayer request (hide, close or reopen).
    /// </summary>
    public class PrayerRequestStatusDTO: PrayerRequestIdDTO
    {
        /// <summary>Gets or sets the new status.</summary>
        public PrayerStatus Status { get; set; }
    }

    /// <summary>
    /// Whether a prayer request is included in the Mass intentions.
    /// </summary>
    public class PrayerRequestMassIntentionDTO: PrayerRequestIdDTO
    {
        /// <summary>Gets or sets whether the request is included in the Mass intentions.</summary>
        public bool IncludedInMassIntentions { get; set; }
    }

    /// <summary>
    /// The paging and search of the prayer chain members.
    /// </summary>
    public class PrayerChainQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// A member to add to the prayer chain.
    /// </summary>
    public class PrayerChainMemberDTO
    {
        /// <summary>Gets or sets the member (Parish.Member.Id) of the signed-in parish.</summary>
        public int MemberId { get; set; }
    }
}
