namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// Query of the readings of one date (ReadingController.GetReadings).
    /// </summary>
    public class ReadingQueryDTO
    {
        /// <summary>Gets or sets the date of the readings as yyyy-MM-dd; null or empty means today.</summary>
        public string? Date { get; set; }
    }

    /// <summary>
    /// One section of a day copied from the USCCB page.
    /// </summary>
    public class ReadingFeedSectionDTO
    {
        /// <summary>Gets or sets the kind (1 First Reading, 2 Responsorial Psalm, 3 Second Reading, 4 Alleluia, 5 Gospel).</summary>
        [JsonPropertyName("kind")]
        public int Kind { get; set; }

        /// <summary>Gets or sets the scripture reference.</summary>
        [JsonPropertyName("reference")]
        public string Reference { get; set; } = string.Empty;

        /// <summary>Gets or sets the one-line summary (the psalm response for a psalm, empty otherwise).</summary>
        [JsonPropertyName("summary")]
        public string Summary { get; set; } = string.Empty;

        /// <summary>Gets or sets the full text, one verse per line.</summary>
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>
    /// One day copied from the USCCB page, saved by the reading sync.
    /// </summary>
    public class ReadingFeedDTO
    {
        /// <summary>Gets or sets the date of the day as yyyy-MM-dd.</summary>
        public string Date { get; set; } = string.Empty;

        /// <summary>Gets or sets the liturgical day, for example "Friday of the Second Week of Advent".</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the translation of the texts.</summary>
        public string Translation { get; set; } = string.Empty;

        /// <summary>Gets or sets the address of the USCCB page.</summary>
        public string SourceUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the sections of the day in Mass order.</summary>
        public List<ReadingFeedSectionDTO> Sections { get; set; } = [];
    }
}
