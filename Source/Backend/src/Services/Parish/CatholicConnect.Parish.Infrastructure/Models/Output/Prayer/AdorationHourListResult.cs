namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// One adoration hour row of the staff list.
    /// </summary>
    public class AdorationHourListResult
    {
        /// <summary>Gets or sets the hour identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the day.</summary>
        public DateTime DayDate { get; set; }

        /// <summary>Gets or sets the start hour, 0 to 23.</summary>
        public int StartHour { get; set; }

        /// <summary>Gets or sets the location.</summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>Gets or sets how many adorers keep the hour.</summary>
        public int Adorers { get; set; }
    }
}
