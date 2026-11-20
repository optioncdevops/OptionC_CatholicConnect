namespace CatholicConnect.Event.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// Output model of one speaker shown under an event card of the dashboard.
    /// </summary>
    public class DashboardCardSpeakerResult: DashboardCardPersonResult
    {
        /// <summary>
        /// Gets or sets the e-mail address of the speaker.
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }
}
