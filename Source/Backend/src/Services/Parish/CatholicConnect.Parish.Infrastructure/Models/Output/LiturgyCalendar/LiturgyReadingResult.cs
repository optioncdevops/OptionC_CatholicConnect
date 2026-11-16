namespace CatholicConnect.Parish.Infrastructure.Models.Output.LiturgyCalendar
{
    /// <summary>
    /// One reading of the liturgy calendar (Parish.usp_LiturgyCalendar_Get over ParishAcutis.LiturgyReading).
    /// </summary>
    public class LiturgyReadingResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the date.</summary>
        public DateTime LiturgyDate { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the first reading.</summary>
        public string? FirstReading { get; set; }

        /// <summary>Gets or sets the psalm.</summary>
        public string? Psalms { get; set; }

        /// <summary>Gets or sets the second reading.</summary>
        public string? SecondReading { get; set; }

        /// <summary>Gets or sets the alleluia.</summary>
        public string? Alleluia { get; set; }

        /// <summary>Gets or sets the gospel.</summary>
        public string? Gospel { get; set; }

        /// <summary>Gets or sets the day of special.</summary>
        public string? DayOfSpecial { get; set; }

        /// <summary>Gets or sets the notes.</summary>
        public string? Notes { get; set; }
    }
}
