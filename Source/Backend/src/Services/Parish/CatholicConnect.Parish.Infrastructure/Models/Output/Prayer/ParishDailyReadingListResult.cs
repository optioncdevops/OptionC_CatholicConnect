namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// One reading row of the staff list.
    /// </summary>
    public class ParishDailyReadingListResult
    {
        /// <summary>Gets or sets the reading identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the day of the reading.</summary>
        public DateTime ReadingDate { get; set; }

        /// <summary>Gets or sets the kind, 1 to 5.</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the scripture reference.</summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>Gets or sets the summary.</summary>
        public string Summary { get; set; } = string.Empty;

        /// <summary>Gets or sets the text of the reading.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the translation credit.</summary>
        public string TextNote { get; set; } = string.Empty;
    }
}
