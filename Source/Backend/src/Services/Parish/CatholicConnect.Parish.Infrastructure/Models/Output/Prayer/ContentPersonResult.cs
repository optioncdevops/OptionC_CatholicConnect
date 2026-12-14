namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// One person row of a staff people list (a novena member or an adorer); the private intention of a member is never returned.
    /// </summary>
    public class ContentPersonResult
    {
        /// <summary>Gets or sets the full name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets when the person joined or signed up.</summary>
        public DateTime JoinedAt { get; set; }

        /// <summary>Gets or sets the daily reminder time of a novena member (HH:mm), empty when none.</summary>
        public string? ReminderTime { get; set; }
    }
}
