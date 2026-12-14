namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The editable columns of a video of the parish (staff, Prayer Content).
    /// </summary>
    public class ParishVideoBaseDTO
    {
        /// <summary>Gets or sets the kind: 1 recorded homily, 2 faith formation video.</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the line under a homily.</summary>
        public string? Subtitle { get; set; }

        /// <summary>Gets or sets the formation filter group.</summary>
        public string? Category { get; set; }

        /// <summary>Gets or sets the length in seconds.</summary>
        public int DurationSeconds { get; set; }

        /// <summary>Gets or sets the address of the video.</summary>
        public string? VideoUrl { get; set; }

        /// <summary>Gets or sets the date the video was published.</summary>
        public DateTime? PublishedOn { get; set; }

        /// <summary>Gets or sets the order among formation videos.</summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// Input of a video save: 0 adds, above 0 changes.
    /// </summary>
    public class ParishVideoDTO: ParishVideoBaseDTO
    {
        /// <summary>Gets or sets the video identifier; 0 when a video is being added.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the videos list: paging, search on title, subtitle and category, sort by publishedOn, title or kind.
    /// </summary>
    public class ParishVideoQueryDTO: PagedQueryDTO
    {
    }
}
