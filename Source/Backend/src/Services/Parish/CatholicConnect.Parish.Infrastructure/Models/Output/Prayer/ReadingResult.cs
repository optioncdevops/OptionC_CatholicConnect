namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The header row of the readings of today (the first result set of the procedure; it is merged into <see cref="TodayReadingsResult"/>).
    /// </summary>
    public class ReadingHeaderRow
    {
        /// <summary>Gets or sets the date of the readings (the server's UTC date).</summary>
        public DateTime ReadingDate { get; set; }

        /// <summary>Gets or sets the link to the USCCB page of the day.</summary>
        public string SourceUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the liturgical day of the readings, for example "Friday of the Second Week of Advent" (empty when the day is not loaded).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the translation the texts come from (empty when none).</summary>
        public string Translation { get; set; } = string.Empty;
    }

    /// <summary>
    /// One Mass reading of the day.
    /// </summary>
    public class ReadingResult
    {
        /// <summary>Gets or sets the kind (1 First Reading, 2 Responsorial Psalm, 3 Second Reading, 4 Alleluia, 5 Gospel).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the scripture reference.</summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>Gets or sets the one-line summary.</summary>
        public string Summary { get; set; } = string.Empty;

        /// <summary>Gets or sets the full text of the reading, one verse per line (empty when only the summary is loaded).</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the translation credit of the text (empty when none).</summary>
        public string TextNote { get; set; } = string.Empty;
    }

    /// <summary>
    /// The Mass readings of today.
    /// </summary>
    public class TodayReadingsResult: ReadingHeaderRow
    {
        /// <summary>Gets or sets the readings of the day by kind (empty when none are loaded).</summary>
        public List<ReadingResult> Readings { get; set; } = [];
    }
}
