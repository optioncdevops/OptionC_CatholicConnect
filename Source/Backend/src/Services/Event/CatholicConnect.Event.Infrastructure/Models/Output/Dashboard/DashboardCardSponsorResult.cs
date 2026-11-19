namespace CatholicConnect.Event.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// Output model of one sponsor shown under an event card of the dashboard.
    /// </summary>
    public class DashboardCardSponsorResult: DashboardCardPersonResult
    {
        /// <summary>
        /// Gets or sets the type of sponsorship: 1 Title Sponsor, 2 Associate Sponsor.
        /// </summary>
        public int SponsorshipType { get; set; }
    }
}
