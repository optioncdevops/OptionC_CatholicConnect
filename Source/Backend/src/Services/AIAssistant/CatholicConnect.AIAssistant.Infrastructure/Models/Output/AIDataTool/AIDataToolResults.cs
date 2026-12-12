namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AIDataTool
{
    /// <summary>
    /// The outcome of a data tool run in the header row of the procedure.
    /// </summary>
    public static class AIDataToolProcedureOutcome
    {
        /// <summary>The tool ran; the rows may be none (TotalCount 0).</summary>
        public const int Ok = 1;

        /// <summary>The role of the user holds no Read right on the page that shows the same data; nothing was read.</summary>
        public const int Denied = 2;
    }

    /// <summary>
    /// The header row of a data tool procedure (the first result set).
    /// </summary>
    public class AIDataToolHeaderResult
    {
        /// <summary>
        /// Gets or sets the outcome (<see cref="AIDataToolProcedureOutcome"/>).
        /// </summary>
        public int Outcome { get; set; }

        /// <summary>
        /// Gets or sets the real number of rows that match, which may be more than the rows returned.
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// Gets or sets the rows counted but not given by name (a person under 18 or with an implausible date of birth).
        /// </summary>
        public int WithheldCount { get; set; }

        /// <summary>
        /// Gets or sets the first day of the period of the tool, in the zone of the diocese; null for a tool with no period.
        /// </summary>
        public DateTime? PeriodStart { get; set; }

        /// <summary>
        /// Gets or sets the last day of the period of the tool; null for a tool with no period.
        /// </summary>
        public DateTime? PeriodEnd { get; set; }

        /// <summary>
        /// Gets or sets the time zone that gave the dates: an IANA id of the diocese, or UTC when none is set; null for a tool with no dates.
        /// </summary>
        public string? TimeZoneId { get; set; }
    }

    /// <summary>
    /// One row of a data tool procedure (the second result set): a label, an optional detail text, two optional dates and an optional number. What each column means is described in scripts 076 and 077.
    /// </summary>
    public class AIDataToolRowResult
    {
        /// <summary>
        /// Gets or sets the main text of the row (a title, a name or the name of a figure).
        /// </summary>
        public string? Label { get; set; }

        /// <summary>
        /// Gets or sets the detail text (an announcement text, a role, a venue); may hold rich text for a message.
        /// </summary>
        public string? Detail { get; set; }

        /// <summary>
        /// Gets or sets the date of the row (a start day, a birthday in the period, the day of a change).
        /// </summary>
        public DateTime? OnDate { get; set; }

        /// <summary>
        /// Gets or sets the last day of the row, when it has one.
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Gets or sets the number of the row (the value of a figure, the recurrence of an event).
        /// </summary>
        public int? Number { get; set; }
    }

    /// <summary>
    /// What a data tool procedure returned: the header and the rows.
    /// </summary>
    public class AIDataToolResult
    {
        /// <summary>
        /// Gets or sets the header row.
        /// </summary>
        public AIDataToolHeaderResult Header { get; set; } = new();

        /// <summary>
        /// Gets or sets the rows, at most the limit that was asked.
        /// </summary>
        public List<AIDataToolRowResult> Rows { get; set; } = [];
    }
}
