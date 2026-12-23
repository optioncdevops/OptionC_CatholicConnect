namespace CatholicConnect.Diocese.Infrastructure.Models.Output.DioceseLeadership
{
    /// <summary>
    /// One row of the leadership history of the diocese (Diocese.usp_DioceseLeadership_Manage ActionId 1).
    /// </summary>
    public class DioceseLeadershipResult
    {
        /// <summary>
        /// Gets or sets the history row identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the office: 1 Bishop, 2 Bishop's Secretary, 3 Vicar General, 4 Administrator.
        /// </summary>
        public int RoleKind { get; set; }

        /// <summary>
        /// Gets or sets the person (dbo.UserDetails.Id) of a holder who is a user of the system, or null for a past holder who is only a name.
        /// </summary>
        public int? PersonId { get; set; }

        /// <summary>
        /// Gets or sets the name shown.
        /// </summary>
        public string PersonName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date the holder joined, or null when it was not recorded.
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// Gets or sets the date the holder ended; null for the current holder.
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Gets or sets the notes, or null.
        /// </summary>
        public string? Notes { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the row is the current holder of the office (it has no end date).
        /// </summary>
        public bool IsCurrent { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of Diocese.usp_DioceseLeadership_Manage (an add returns the new id when positive).
    /// </summary>
    public enum DioceseLeadershipStatus
    {
        /// <summary>The end date is before the start date, or a past row has no start or end date.</summary>
        DatesInvalid = -3,

        /// <summary>The period overlaps another holder of the same office.</summary>
        PeriodOverlaps = -5,

        /// <summary>The row is the current holder: it cannot take an end date and cannot be deleted.</summary>
        CurrentHolder = -6,

        /// <summary>The history row does not exist in the diocese.</summary>
        NotFound = 0,

        /// <summary>The history row was updated or deleted.</summary>
        Done = 1
    }
}
