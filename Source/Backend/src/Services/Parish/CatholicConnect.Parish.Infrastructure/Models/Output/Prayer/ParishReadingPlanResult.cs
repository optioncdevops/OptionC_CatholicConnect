namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The columns every reading plan output of the staff page shows.
    /// </summary>
    public class ParishReadingPlanBaseResult
    {
        /// <summary>Gets or sets the plan identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day the plan is shown.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the last day the plan is shown.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets a value indicating whether members see the plan.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One reading plan row of the staff list.
    /// </summary>
    public class ParishReadingPlanListResult: ParishReadingPlanBaseResult
    {
        /// <summary>Gets or sets the number of passages.</summary>
        public int ItemCount { get; set; }

        /// <summary>Gets or sets how many members read at least one passage of the plan.</summary>
        public int ReaderCount { get; set; }
    }

    /// <summary>
    /// One passage of a reading plan.
    /// </summary>
    public class ParishReadingPlanItemResult
    {
        /// <summary>Gets or sets the position, from 1.</summary>
        public int Position { get; set; }

        /// <summary>Gets or sets the scripture reference.</summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>Gets or sets the title of the passage.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets how many members marked the passage as read.</summary>
        public int ReadCount { get; set; }
    }

    /// <summary>
    /// One reading plan with its passages.
    /// </summary>
    public class ParishReadingPlanDetailResult: ParishReadingPlanBaseResult
    {
        /// <summary>Gets or sets the passages in reading order.</summary>
        public List<ParishReadingPlanItemResult> Items { get; set; } = [];
    }
}
