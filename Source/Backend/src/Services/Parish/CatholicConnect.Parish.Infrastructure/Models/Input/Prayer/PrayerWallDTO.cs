namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The category of a prayer request (Parish.PrayerRequest.Category).
    /// </summary>
    public enum PrayerCategory
    {
        /// <summary>Healing.</summary>
        Healing = 1,

        /// <summary>Repose of the soul.</summary>
        ReposeOfTheSoul = 2,

        /// <summary>Family.</summary>
        Family = 3,

        /// <summary>Thanksgiving.</summary>
        Thanksgiving = 4,

        /// <summary>Guidance.</summary>
        Guidance = 5,

        /// <summary>Any other intention.</summary>
        Other = 6
    }

    /// <summary>
    /// Who can read a prayer request (Parish.PrayerRequest.Audience).
    /// </summary>
    public enum PrayerAudience
    {
        /// <summary>The parish prayer wall, shown for 30 days.</summary>
        PrayerWall = 1,

        /// <summary>The prayer chain members only.</summary>
        PrayerChain = 2,

        /// <summary>The clergy only.</summary>
        Clergy = 3
    }

    /// <summary>
    /// The status of a prayer request (Parish.PrayerRequest.Status).
    /// </summary>
    public enum PrayerStatus
    {
        /// <summary>Open: shown on the wall when the audience is the prayer wall.</summary>
        Active = 1,

        /// <summary>Closed by the requester or by staff.</summary>
        Closed = 2,

        /// <summary>Hidden by staff.</summary>
        Hidden = 3,

        /// <summary>A wall request that waits for the parish office to approve it; it is not on the wall yet.</summary>
        PendingApproval = 4,

        /// <summary>A wall request the parish office did not approve; it never appears on the wall.</summary>
        Declined = 5
    }

    /// <summary>
    /// The form of a new prayer request (the member page). The parish, the user and the audit values are the token's.
    /// </summary>
    public class PrayerWallRequestDTO
    {
        /// <summary>Gets or sets who the prayer is for.</summary>
        public string PrayFor { get; set; } = string.Empty;

        /// <summary>Gets or sets the category.</summary>
        public PrayerCategory Category { get; set; }

        /// <summary>Gets or sets the intention text (optional, empty when the member shares nothing more).</summary>
        public string Intention { get; set; } = string.Empty;

        /// <summary>Gets or sets the name the wall shows instead of the member's first name and initial (for example "Tom &amp; Jenny"); empty for the default name.</summary>
        public string PostedAs { get; set; } = string.Empty;

        /// <summary>Gets or sets who can read the request.</summary>
        public PrayerAudience Audience { get; set; }

        /// <summary>Gets or sets whether the wall shows the request as anonymous.</summary>
        public bool IsAnonymous { get; set; }

        /// <summary>Gets or sets whether the request is included in the Prayers of the Faithful on Sunday.</summary>
        public bool IncludeInPrayersOfFaithful { get; set; }
    }

    /// <summary>
    /// The paging and the category filter of the prayer wall.
    /// </summary>
    public class PrayerWallQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category filter, or null for every category.</summary>
        public PrayerCategory? Category { get; set; }
    }

    /// <summary>
    /// The paging of the caller's own prayer requests.
    /// </summary>
    public class PrayerMineQueryDTO: PagedQueryDTO
    {
    }
}
