namespace CatholicConnect.Parish.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// The clock of the dashboard: the time of the server and the time zone of the parish's diocese, so "today" and "now" do not depend on the clock or the zone of the browser.
    /// </summary>
    public class ParishClockResult
    {
        /// <summary>Gets or sets the time of the server (UTC).</summary>
        public DateTime UtcNow { get; set; }

        /// <summary>Gets or sets the time zone of the diocese (an IANA id such as America/Chicago), or null when the diocese has none.</summary>
        public string? TimeZoneId { get; set; }
    }
}
