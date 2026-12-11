namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// One livestream event row of the staff list.
    /// </summary>
    public class LivestreamEventListResult
    {
        /// <summary>Gets or sets the event identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the presider.</summary>
        public string Presider { get; set; } = string.Empty;

        /// <summary>Gets or sets the start (UTC).</summary>
        public DateTime StartsAt { get; set; }

        /// <summary>Gets or sets the end (UTC).</summary>
        public DateTime EndsAt { get; set; }

        /// <summary>Gets or sets the schedule text.</summary>
        public string WhenText { get; set; } = string.Empty;

        /// <summary>Gets or sets the tag.</summary>
        public string Tag { get; set; } = string.Empty;

        /// <summary>Gets or sets the stream address.</summary>
        public string StreamUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the replay address.</summary>
        public string ReplayUrl { get; set; } = string.Empty;
    }
}
