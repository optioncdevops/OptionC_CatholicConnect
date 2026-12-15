namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The outcome of the reading plan toggle (the Result column).
    /// </summary>
    public class ReadingPlanSaveResult
    {
        /// <summary>Gets or sets the outcome code (see <see cref="ReadingPlanOutcome"/>).</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The values of the Result column of the reading plan toggle.
    /// </summary>
    public enum ReadingPlanOutcome
    {
        /// <summary>No such plan available to the parish, or no such passage in it.</summary>
        NotFound = 0,

        /// <summary>The passage was marked read.</summary>
        Read = 1,

        /// <summary>The passage was marked unread again (the second press).</summary>
        Unread = 2
    }

    /// <summary>
    /// One passage of the reading plan with the caller's mark.
    /// </summary>
    public class ReadingPlanItemResult
    {
        /// <summary>Gets or sets the plan the passage belongs to (the procedure returns the passages of every running plan in one result set; the repository groups them).</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public int PlanId { get; set; }

        /// <summary>Gets or sets the position in the plan (1 to the number of passages).</summary>
        public int Position { get; set; }

        /// <summary>Gets or sets the scripture reference.</summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>Gets or sets the title of the passage.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the caller has read the passage.</summary>
        public bool IsRead { get; set; }
    }

    /// <summary>
    /// The reading plan that runs today with the caller's progress (Id 0 and no passages when none runs).
    /// </summary>
    public class ReadingPlanResult
    {
        /// <summary>Gets or sets the plan identifier (0 when no plan runs).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of passages the caller has read.</summary>
        public int ReadCount { get; set; }

        /// <summary>Gets or sets the number of passages of the plan.</summary>
        public int TotalCount { get; set; }

        /// <summary>Gets or sets the passages in order.</summary>
        public List<ReadingPlanItemResult> Items { get; set; } = [];
    }
}
