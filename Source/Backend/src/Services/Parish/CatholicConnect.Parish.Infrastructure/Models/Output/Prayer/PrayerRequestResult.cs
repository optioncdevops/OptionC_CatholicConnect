namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// One prayer request on the staff page, with the real requester whatever the anonymous flag.
    /// </summary>
    public class PrayerRequestListResult
    {
        /// <summary>Gets or sets the request identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets who the prayer is for.</summary>
        public string PrayFor { get; set; } = string.Empty;

        /// <summary>Gets or sets the intention text.</summary>
        public string Intention { get; set; } = string.Empty;

        /// <summary>Gets or sets the category (1 to 6).</summary>
        public int Category { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the audience (1 to 3).</summary>
        public int Audience { get; set; }

        /// <summary>Gets or sets the audience name.</summary>
        public string AudienceName { get; set; } = string.Empty;

        /// <summary>Gets or sets the requester's name.</summary>
        public string RequesterName { get; set; } = string.Empty;

        /// <summary>Gets or sets the requester's e-mail (the login).</summary>
        public string RequesterEmail { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the wall shows it as anonymous.</summary>
        public bool IsAnonymous { get; set; }

        /// <summary>Gets or sets whether it is included in the Prayers of the Faithful on Sunday.</summary>
        public bool IncludeInPrayersOfFaithful { get; set; }

        /// <summary>Gets or sets whether staff included it in the Mass intentions.</summary>
        public bool IncludedInMassIntentions { get; set; }

        /// <summary>Gets or sets the status (1 to 3).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the status name.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets how many people prayed.</summary>
        public int PrayedCount { get; set; }

        /// <summary>Gets or sets whether the caller already offered a prayer for the request.</summary>
        public bool HasPrayed { get; set; }

        /// <summary>Gets or sets whether the caller created the request.</summary>
        public bool IsMine { get; set; }

        /// <summary>Gets or sets when it was posted (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// One prayer request read by its identifier: the same columns as a list row.
    /// </summary>
    public class PrayerWallRequestResult: PrayerRequestListResult
    {
    }

    /// <summary>
    /// One member of the prayer chain.
    /// </summary>
    public class PrayerChainMemberResult
    {
        /// <summary>Gets or sets the chain row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member identifier.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the member's name.</summary>
        public string MemberName { get; set; } = string.Empty;

        /// <summary>Gets or sets the member's e-mail.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets whether the member is active in the chain.</summary>
        public bool IsActive { get; set; }
    }
}
