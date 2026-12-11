namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The outcome of a prayer procedure that changes a row: a positive new id for an insert, otherwise the values of PrayerOutcome.
    /// </summary>
    public class PrayerSaveResult
    {
        /// <summary>Gets or sets the new id (insert), or the outcome code (see <see cref="PrayerOutcome"/>).</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The refusals of a prayer procedure (the Result column of the changing actions); a positive Result is the new id of an insert.
    /// </summary>
    public enum PrayerOutcome
    {
        /// <summary>The prayer chain add found the member is not a live member of the parish.</summary>
        NotAMember = -2,

        /// <summary>The member is already in the prayer chain.</summary>
        Conflict = -1,

        /// <summary>No such request, member or chain row for the caller in the parish.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1,

        /// <summary>The caller's earlier prayer was withdrawn (the second press of "I prayed").</summary>
        Withdrawn = 2
    }

    /// <summary>
    /// One intention on the prayer wall.
    /// </summary>
    public class PrayerWallItemResult
    {
        /// <summary>Gets or sets the request identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets who or what the prayer is for.</summary>
        public string PrayFor { get; set; } = string.Empty;

        /// <summary>Gets or sets the category (1 to 6).</summary>
        public int Category { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the intention text.</summary>
        public string Intention { get; set; } = string.Empty;

        /// <summary>Gets or sets who posted it: "Anonymous" or the first name and the initial of the last name.</summary>
        public string PostedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets when it was posted (UTC).</summary>
        public DateTime PostedAt { get; set; }

        /// <summary>Gets or sets how many people prayed.</summary>
        public int PrayedCount { get; set; }

        /// <summary>Gets or sets whether the caller already prayed for it.</summary>
        public bool HasPrayed { get; set; }

        /// <summary>Gets or sets whether the caller posted it.</summary>
        public bool IsMine { get; set; }
    }

    /// <summary>
    /// The figures above the prayer wall.
    /// </summary>
    public class PrayerWallSummaryResult
    {
        /// <summary>Gets or sets the number of intentions on the wall.</summary>
        public int IntentionCount { get; set; }

        /// <summary>Gets or sets the number of prayers offered for them.</summary>
        public long PrayerCount { get; set; }

        /// <summary>Gets or sets the number of active prayer chain members.</summary>
        public int ChainMemberCount { get; set; }
    }

    /// <summary>
    /// One of the caller's own prayer requests.
    /// </summary>
    public class MyPrayerRequestResult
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

        /// <summary>Gets or sets whether it was posted anonymously.</summary>
        public bool IsAnonymous { get; set; }

        /// <summary>Gets or sets when it was posted (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the status (1 to 3).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the status name.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets how many people prayed.</summary>
        public int PrayedCount { get; set; }

        /// <summary>Gets or sets whether staff included it in the Mass intentions.</summary>
        public bool IncludedInMassIntentions { get; set; }
    }
}
