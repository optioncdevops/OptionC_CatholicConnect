namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// One rosary gathering of the parish as the member page shows it.
    /// </summary>
    public class RosaryGatheringResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the schedule line.</summary>
        public string WhenText { get; set; } = string.Empty;

        /// <summary>Gets or sets the tag.</summary>
        public string Tag { get; set; } = string.Empty;
    }
}
