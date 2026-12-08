namespace CatholicConnect.Seminary.Infrastructure.Models.Input.Seminarian
{
    /// <summary>
    /// The list of seminarians: paging, search, sort and the status and stage filters.
    /// </summary>
    public class SeminarianQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the status filter (1 Active to 7 Closed), or null for all.</summary>
        public byte? Status { get; set; }

        /// <summary>Gets or sets the stage filter (1 to 5), or null for all.</summary>
        public byte? StageId { get; set; }
    }

    /// <summary>
    /// The Change Status form (URD 8.5, 8.8; Formation Decisions group): the change, its date, reason and summary, the expected return of a leave and, for a Minor Seminary transition, where
    /// the seminarian goes or why he does not continue.
    /// </summary>
    public class ChangeStatusDTO
    {
        /// <summary>Gets or sets the seminarian.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the change: 1 Leave Of Absence, 2 Return From Leave, 3 Withdrawal, 4 Dismissal, 5 Readmission, 6 Minor Seminary Transition.</summary>
        public byte ChangeType { get; set; }

        /// <summary>Gets or sets the day the change takes effect.</summary>
        public DateTime EffectiveDate { get; set; }

        /// <summary>Gets or sets the expected return (a leave only), or null.</summary>
        public DateTime? ExpectedReturnDate { get; set; }

        /// <summary>Gets or sets the reason (required for a leave, a withdrawal and a dismissal), or null.</summary>
        public int? ReasonId { get; set; }

        /// <summary>Gets or sets the summary.</summary>
        public string Summary { get; set; } = string.Empty;

        /// <summary>Gets or sets the seminary of the portal he moves to (a transition), or null.</summary>
        public int? ToSeminaryId { get; set; }

        /// <summary>Gets or sets the name of a seminary outside the portal he moves to (a transition), or null.</summary>
        public string? ToSeminaryName { get; set; }

        /// <summary>Gets or sets a value indicating whether the minor seminary was completed (a transition).</summary>
        public bool IsCompleted { get; set; }

        /// <summary>Gets or sets the recommendation (a transition), or null.</summary>
        public string? Recommendation { get; set; }

        /// <summary>Gets or sets the new path (a transition): 2 College, 3 Pre-Theology, or null.</summary>
        public byte? NewPath { get; set; }

        /// <summary>Gets or sets a value indicating whether the minor seminarian does not continue (a transition).</summary>
        public bool NotContinuing { get; set; }

        /// <summary>Gets or sets why he does not continue, or null.</summary>
        public string? NotContinuedReason { get; set; }
    }
}
