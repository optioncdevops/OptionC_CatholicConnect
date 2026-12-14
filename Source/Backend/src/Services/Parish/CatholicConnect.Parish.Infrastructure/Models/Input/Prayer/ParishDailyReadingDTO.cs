namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The editable columns of a Mass reading the parish enters for a day (staff, Prayer Content); it replaces the church-wide reading of the same kind.
    /// </summary>
    public class ParishDailyReadingBaseDTO
    {
        /// <summary>Gets or sets the day of the reading; only the date part is used.</summary>
        public DateTime? ReadingDate { get; set; }

        /// <summary>Gets or sets the kind: 1 first reading, 2 responsorial psalm, 3 second reading, 4 alleluia, 5 gospel.</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the scripture reference.</summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>Gets or sets the one-line summary.</summary>
        public string? Summary { get; set; }

        /// <summary>Gets or sets the text of the reading, plain text.</summary>
        public string? Text { get; set; }

        /// <summary>Gets or sets the translation credit.</summary>
        public string? TextNote { get; set; }
    }

    /// <summary>
    /// Input of a reading save: 0 adds, above 0 changes.
    /// </summary>
    public class ParishDailyReadingDTO: ParishDailyReadingBaseDTO
    {
        /// <summary>Gets or sets the reading identifier; 0 when a reading is being added.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the readings list: paging, search on reference and summary, sort by date, kind or reference.
    /// </summary>
    public class ParishDailyReadingQueryDTO: PagedQueryDTO
    {
    }
}
