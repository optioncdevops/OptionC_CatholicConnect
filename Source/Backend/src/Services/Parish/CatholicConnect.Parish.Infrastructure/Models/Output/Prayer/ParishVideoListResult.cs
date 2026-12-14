namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// One video row of the staff list.
    /// </summary>
    public class ParishVideoListResult
    {
        /// <summary>Gets or sets the video identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind: 1 recorded homily, 2 faith formation video.</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the subtitle.</summary>
        public string Subtitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the formation category.</summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>Gets or sets the length in seconds.</summary>
        public int DurationSeconds { get; set; }

        /// <summary>Gets or sets the video address.</summary>
        public string VideoUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the publication date.</summary>
        public DateTime PublishedOn { get; set; }

        /// <summary>Gets or sets the order among formation videos.</summary>
        public int SortOrder { get; set; }
    }
}
